using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace IFLife
{
    public enum IncomingKind { Connected, Message, Disconnected, Error }
    public sealed class RoomTransport : IDisposable
    {
        public struct Incoming { public string peer,text; public IncomingKind kind; }
        public readonly ConcurrentQueue<Incoming> Inbox=new ConcurrentQueue<Incoming>();
        readonly ConcurrentDictionary<string,Peer> peers=new ConcurrentDictionary<string,Peer>();
        readonly object lifecycle=new object();
        TcpListener listener;volatile bool stopped;
        sealed class Peer : IDisposable
        {
            public readonly TcpClient socket;
            public readonly BlockingCollection<string> outgoing=new BlockingCollection<string>(32);
            int disposed;
            public Peer(TcpClient socket){this.socket=socket;}
            public void Dispose(){if(Interlocked.Exchange(ref disposed,1)==0){outgoing.CompleteAdding();socket.Close();}}
        }
        public void Host(int port)
        {
            if(port<1||port>65535)throw new ArgumentOutOfRangeException(nameof(port));
            lock(lifecycle){if(stopped||listener!=null)throw new InvalidOperationException("Transport unavailable.");listener=new TcpListener(IPAddress.Any,port);listener.Start();}
            new Thread(()=>{
                while(!stopped)try{
                    var socket=listener.AcceptTcpClient();
                    lock(lifecycle){if(stopped||peers.Count>=3){socket.Close();continue;}Attach(Guid.NewGuid().ToString("N"),socket,true);}
                }catch(SocketException){if(!stopped)Event("",IncomingKind.Error,"Listener stopped.");break;}catch(ObjectDisposedException){break;}
            }){IsBackground=true}.Start();
        }
        public void Connect(string address,int port)
        {
            if(string.IsNullOrWhiteSpace(address)||port<1||port>65535)throw new ArgumentException("Invalid address or port.");
            var socket=new TcpClient();
            lock(lifecycle){if(stopped||!peers.TryAdd("server",new Peer(socket)))throw new InvalidOperationException("Transport unavailable.");}
            new Thread(()=>{
                try {
                    var pending=socket.BeginConnect(address,port,null,null);
                    using(pending.AsyncWaitHandle)if(!pending.AsyncWaitHandle.WaitOne(TimeSpan.FromSeconds(8)))throw new IOException("Connection timed out.");
                    socket.EndConnect(pending);
                    lock(lifecycle){if(stopped){socket.Close();return;}Peer previous;peers.TryRemove("server",out previous);Attach("server",socket,false);}
                }catch(Exception e){Disconnect("server");if(!stopped)Event("server",IncomingKind.Error,"Connection failed: "+e.Message);}
            }){IsBackground=true}.Start();
        }
        void Attach(string id,TcpClient socket,bool server)
        {
            socket.NoDelay=true;socket.SendTimeout=2000;
            var peer=new Peer(socket);peers[id]=peer;
            if(server)Event(id,IncomingKind.Connected,"");
            new Thread(()=>{
                try {using(var writer=new StreamWriter(socket.GetStream(),new UTF8Encoding(false))){
                    writer.AutoFlush=true;foreach(var frame in peer.outgoing.GetConsumingEnumerable())writer.WriteLine(frame);
                }}catch(IOException){}catch(ObjectDisposedException){}catch(SocketException){}
                finally{peer.Dispose();}
            }){IsBackground=true}.Start();
            new Thread(()=>{
                try {using(var reader=new StreamReader(socket.GetStream(),new UTF8Encoding(false,true))){
                    var frame=new StringBuilder();int ch;
                    while(!stopped&&(ch=reader.Read())!=-1){
                        if(ch=='\n'){
                            if(Inbox.Count>=256)break;
                            Event(id,IncomingKind.Message,frame.ToString());frame.Clear();
                        }else if(ch!='\r'){frame.Append((char)ch);if(frame.Length>32768)break;}
                    }
                }}catch(IOException){}catch(ObjectDisposedException){}catch(SocketException){}catch(DecoderFallbackException){}
                finally{Peer removed;peers.TryRemove(id,out removed);peer.Dispose();Event(id,IncomingKind.Disconnected,"");}
            }){IsBackground=true}.Start();
        }
        void Event(string peer,IncomingKind kind,string text){Inbox.Enqueue(new Incoming{peer=peer,kind=kind,text=text});}
        public void Disconnect(string id){Peer peer;if(peers.TryRemove(id,out peer))peer.Dispose();}
        public bool Send(string id,string text)
        {
            if(text==null||text.Length>32768||text.IndexOf('\n')>=0||text.IndexOf('\r')>=0)return false;
            Peer peer;if(!peers.TryGetValue(id,out peer))return false;
            try {if(peer.outgoing.TryAdd(text))return true;}catch(InvalidOperationException){}
            Disconnect(id);return false;
        }
        public void Broadcast(string text){foreach(var id in peers.Keys)Send(id,text);}
        public void Dispose(){lock(lifecycle){stopped=true;if(listener!=null)listener.Stop();foreach(var id in peers.Keys)Disconnect(id);}}
    }
}
