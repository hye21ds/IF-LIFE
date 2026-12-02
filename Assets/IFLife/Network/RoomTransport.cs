using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace IFLife
{
    // UTF-8 newline frames. No Unity API is called from socket threads.
    public sealed class RoomTransport : IDisposable
    {
        public struct Incoming { public string peer,text; }
        public readonly ConcurrentQueue<Incoming> Inbox=new ConcurrentQueue<Incoming>();
        readonly ConcurrentDictionary<string,TcpClient> peers=new ConcurrentDictionary<string,TcpClient>();
        readonly ConcurrentDictionary<string,StreamWriter> writers=new ConcurrentDictionary<string,StreamWriter>();
        TcpListener listener; volatile bool stopped; int connections;
        public void Host(int port)
        {
            listener=new TcpListener(IPAddress.Any,port);listener.Start();
            new Thread(()=>{while(!stopped)try{
                var socket=listener.AcceptTcpClient();
                if(Interlocked.Increment(ref connections)>3){Interlocked.Decrement(ref connections);socket.Close();continue;}
                Attach(Guid.NewGuid().ToString("N"),socket,true);
            }catch(SocketException){if(!stopped)Enqueue("","!error");break;}catch(ObjectDisposedException){break;}}){IsBackground=true}.Start();
        }
        public void Connect(string address,int port)
        {
            new Thread(()=>{try {var c=new TcpClient();peers["server"]=c;c.Connect(address,port);if(stopped){c.Close();return;}Attach("server",c,false);}
                catch(Exception e){Enqueue("server","!error:"+e.GetType().Name);}}){IsBackground=true}.Start();
        }
        void Attach(string id,TcpClient client,bool server)
        {
            client.NoDelay=true;client.SendTimeout=1000;
            peers[id]=client;writers[id]=new StreamWriter(client.GetStream(),new UTF8Encoding(false)){AutoFlush=true};
            if(server)Enqueue(id,"!connected");
            new Thread(()=>{
                try {using(var reader=new StreamReader(client.GetStream(),Encoding.UTF8)){
                    var frame=new StringBuilder();int ch;
                    while(!stopped&&(ch=reader.Read())!=-1){
                        if(ch=='\n'){Enqueue(id,frame.ToString());frame.Clear();}
                        else if(ch!='\r'){frame.Append((char)ch);if(frame.Length>32768)break;}
                    }
                }}catch(IOException){}catch(ObjectDisposedException){}
                finally{TcpClient removed;StreamWriter writer;peers.TryRemove(id,out removed);writers.TryRemove(id,out writer);client.Close();if(server)Interlocked.Decrement(ref connections);Enqueue(id,"!disconnected");}
            }){IsBackground=true}.Start();
        }
        void Enqueue(string id,string text)
        {if(Inbox.Count<256)Inbox.Enqueue(new Incoming{peer=id,text=text});else {TcpClient c;if(peers.TryGetValue(id,out c))c.Close();}}
        public void Send(string id,string text)
        {StreamWriter writer;if(writers.TryGetValue(id,out writer))try{writer.WriteLine(text);}catch(Exception){TcpClient c;if(peers.TryGetValue(id,out c))c.Close();}}
        public void Broadcast(string text){foreach(var id in writers.Keys)Send(id,text);}
        public void Dispose(){stopped=true;if(listener!=null)listener.Stop();foreach(var p in peers.Values)p.Close();}
    }
}
