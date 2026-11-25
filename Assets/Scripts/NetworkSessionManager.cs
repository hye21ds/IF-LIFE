using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace IFLife {
// Transport only: all game decisions are performed on Unity's main thread by the host.
public sealed class NetworkSessionManager : IDisposable {
    public class Peer { public TcpClient tcp; public StreamWriter writer; public int player=-1,lastSequence; public volatile bool closed; }
    public class Incoming { public Peer peer; public string text; }
    public readonly ConcurrentQueue<Incoming> inbox=new ConcurrentQueue<Incoming>();
    readonly List<Peer> peers=new List<Peer>(); TcpListener listener; volatile bool stopping;
    public bool host; public Peer server; public int Port {get{return ((IPEndPoint)listener.LocalEndpoint).Port;}}
    public void Host(int port=24740){host=true;listener=new TcpListener(IPAddress.Any,port);listener.Start();new Thread(()=>{while(!stopping){try{var tcp=listener.AcceptTcpClient();var p=Attach(tcp);inbox.Enqueue(new Incoming{peer=p,text="CONNECTED"});}catch{break;}}}){IsBackground=true}.Start();}
    public void Connect(string ip,int port=24740){host=false;var tcp=new TcpClient();var task=tcp.ConnectAsync(ip,port);if(!task.Wait(4000)){tcp.Close();throw new IOException("연결 시간이 초과되었습니다.");}server=Attach(tcp);}
    Peer Attach(TcpClient tcp){tcp.NoDelay=true;var p=new Peer{tcp=tcp,writer=new StreamWriter(tcp.GetStream(),new UTF8Encoding(false)){AutoFlush=true}};lock(peers)peers.Add(p);new Thread(()=>{try{using(var r=new StreamReader(tcp.GetStream(),Encoding.UTF8)){string line;while(!stopping&&(line=r.ReadLine())!=null){if(line.Length>262144)break;inbox.Enqueue(new Incoming{peer=p,text=line});}}}catch{}finally{p.closed=true;inbox.Enqueue(new Incoming{peer=p,text="DISCONNECTED"});}}){IsBackground=true}.Start();return p;}
    public void Send(Peer p,string text){if(p==null||p.closed)return;try{lock(p.writer)p.writer.WriteLine(text);}catch{p.closed=true;}}
    public void Broadcast(string text){lock(peers)foreach(var p in peers)if(p.player>=0)Send(p,text);}
    public void Dispose(){stopping=true;listener?.Stop();lock(peers)foreach(var p in peers){p.closed=true;p.tcp.Close();} }
}
[Serializable] public class Packet {public string type,text;public int player,value,serial,sequence;public Session state;}
}
