using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace IFLife {
// A separate physics world keeps the dice tray independent of the 2D board UI.
public sealed class PhysicalDiceTable : IDisposable {
    public Action<float> Impact;
    readonly Scene scene;
    readonly PhysicsScene physics;
    readonly GameObject root;
    readonly Rigidbody[] bodies;
    public int Count {get{return bodies.Length;}}
    readonly Vector3 origin=new Vector3(10000,10000,10000);
    readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();
    readonly bool graphics;
    bool editorPhysics;
    SimulationMode previousSimulationMode;
    Camera camera;
    System.Random random;
    float accumulator,quiet;
    int nudges;
    public float Elapsed {get;private set;}
    public bool Settled {get;private set;}
    public RenderTexture Texture {get;private set;}
    static readonly Vector3[] Normals={Vector3.up,Vector3.down,Vector3.right,Vector3.left,Vector3.forward,Vector3.back};
    static readonly int[] Values={1,6,3,4,2,5};
    public int First {get{return UpperFace(bodies[0].rotation);}}
    public int Second {get{return Count>1?UpperFace(bodies[1].rotation):0;}}
    public PhysicalDiceTable(bool graphics=true,int count=2){
        bodies=new Rigidbody[Mathf.Clamp(count,1,2)];
        this.graphics=graphics;
#if UNITY_EDITOR
        if(!Application.isPlaying){scene=SceneManager.GetActiveScene();editorPhysics=true;previousSimulationMode=Physics.simulationMode;Physics.simulationMode=SimulationMode.Script;}else
#endif
        scene=SceneManager.CreateScene("IF LIFE Dice "+Guid.NewGuid().ToString("N"),new CreateSceneParameters(LocalPhysicsMode.Physics3D));
        physics=scene.GetPhysicsScene();
        root=new GameObject("Independent physical dice tray");SceneManager.MoveGameObjectToScene(root,scene);root.transform.position=origin;
        var surface=new PhysicsMaterial("Dice tray contact"){dynamicFriction=.65f,staticFriction=.7f,bounciness=.28f};owned.Add(surface);
        Material ivory=null,gold=null,tray=null;
        if(graphics){ivory=Material(new Color(1,.94f,.84f),.12f,.75f);gold=Material(new Color(1,.64f,.08f),.82f,.92f);tray=Material(new Color(.055f,.09f,.15f),.05f,.35f);}
        Box("Tray floor",new Vector3(0,-.18f,0),new Vector3(8,.36f,5.5f),surface,tray);
        Box("Left rail",new Vector3(-4.05f,.65f,0),new Vector3(.25f,1.6f,5.7f),surface,tray);
        Box("Right rail",new Vector3(4.05f,.65f,0),new Vector3(.25f,1.6f,5.7f),surface,tray);
        Box("Back rail",new Vector3(0,.65f,2.8f),new Vector3(8.3f,1.6f,.25f),surface,tray);
        Box("Front rail",new Vector3(0,.65f,-2.8f),new Vector3(8.3f,1.6f,.25f),surface,tray);
        Mesh rounded=graphics?RoundedCube():null;
        for(int i=0;i<Count;i++){
            var die=Box("Physical die "+(i+1),new Vector3(Count==1?0:i==0?-1.4f:1.4f,3,0),Vector3.one,surface,ivory);
            if(graphics){die.GetComponent<MeshFilter>().sharedMesh=rounded;AddPips(die.transform,gold);}
            if(graphics){var sound=die.AddComponent<DiceContactSound>();sound.contact=speed=>Impact?.Invoke(speed);}
            var body=die.AddComponent<Rigidbody>();body.mass=1;body.linearDamping=.18f;body.angularDamping=.32f;body.maxAngularVelocity=35;body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;body.solverIterations=12;body.solverVelocityIterations=6;bodies[i]=body;
        }
        if(graphics){
            Texture=new RenderTexture(900,600,24,RenderTextureFormat.ARGB32);Texture.antiAliasing=4;Texture.Create();owned.Add(Texture);
            var cameraObject=Child("Dice camera");camera=cameraObject.AddComponent<Camera>();camera.enabled=false;camera.orthographic=true;camera.orthographicSize=2.85f;camera.aspect=1.5f;camera.nearClipPlane=.1f;camera.farClipPlane=40;camera.cullingMask=1<<30;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(0,0,0,0);camera.targetTexture=Texture;
            camera.transform.position=origin+new Vector3(0,9,-.01f);camera.transform.LookAt(origin+new Vector3(0,.25f,0));
            var key=Child("Warm key light").AddComponent<Light>();key.type=LightType.Point;key.range=20;key.intensity=5;key.color=new Color(1,.91f,.75f);key.cullingMask=1<<30;key.transform.position=origin+new Vector3(-3,6,-3);
            var fill=Child("Cool fill light").AddComponent<Light>();fill.type=LightType.Point;fill.range=18;fill.intensity=3;fill.color=new Color(.65f,.78f,1);fill.cullingMask=1<<30;fill.transform.position=origin+new Vector3(3,5,2);
        }
    }
    GameObject Child(string name){var go=new GameObject(name);go.layer=30;go.transform.SetParent(root.transform,false);return go;}
    GameObject Box(string name,Vector3 position,Vector3 scale,PhysicsMaterial contact,Material material){
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.layer=30;go.transform.SetParent(root.transform,false);go.transform.localPosition=position;go.transform.localScale=scale;go.GetComponent<Collider>().sharedMaterial=contact;go.GetComponent<Renderer>().enabled=graphics&&name.StartsWith("Physical die ",StringComparison.Ordinal);if(graphics)go.GetComponent<Renderer>().sharedMaterial=material;return go;
    }
    Material Material(Color color,float metallic,float gloss){var prototype=Resources.Load<Material>("Dice/physical-dice-material");var m=prototype!=null?new Material(prototype):new Material(Shader.Find("Standard"));m.color=color;m.SetFloat("_Metallic",metallic);m.SetFloat("_Glossiness",gloss);owned.Add(m);return m;}
    Mesh RoundedCube(){
        var vertices=new List<Vector3>();var normals=new List<Vector3>();var triangles=new List<int>();const int steps=8;
        foreach(var normal in Normals){Vector3 u=Mathf.Abs(normal.y)>.5f?Vector3.right:Vector3.up;Vector3 v=Vector3.Cross(normal,u);int offset=vertices.Count;
            for(int y=0;y<=steps;y++)for(int x=0;x<=steps;x++){
                Vector3 p=normal*.5f+u*((float)x/steps-.5f)+v*((float)y/steps-.5f);Vector3 core=new Vector3(Mathf.Clamp(p.x,-.39f,.39f),Mathf.Clamp(p.y,-.39f,.39f),Mathf.Clamp(p.z,-.39f,.39f));Vector3 n=(p-core).normalized;vertices.Add(core+n*.11f);normals.Add(n);
            }
            for(int y=0;y<steps;y++)for(int x=0;x<steps;x++){int a=offset+y*(steps+1)+x,b=a+1,c=a+steps+1,d=c+1;triangles.AddRange(new[]{a,b,c,b,d,c});}
        }
        var mesh=new Mesh{name="Rounded ivory die"};mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();owned.Add(mesh);return mesh;
    }
    void AddPips(Transform die,Material material){
        for(int face=0;face<6;face++){
            int value=Values[face];var points=new List<Vector2>();if(value%2==1)points.Add(Vector2.zero);if(value>=2){points.Add(new Vector2(-.22f,-.22f));points.Add(new Vector2(.22f,.22f));}if(value>=4){points.Add(new Vector2(-.22f,.22f));points.Add(new Vector2(.22f,-.22f));}if(value==6){points.Add(new Vector2(-.22f,0));points.Add(new Vector2(.22f,0));}
            Vector3 n=Normals[face],u=Mathf.Abs(n.y)>.5f?Vector3.right:Vector3.up,v=Vector3.Cross(n,u);
            foreach(var point in points){var pip=GameObject.CreatePrimitive(PrimitiveType.Sphere);pip.name="Gold pip "+value;pip.layer=30;pip.transform.SetParent(die,false);pip.transform.localPosition=n*.499f+u*point.x+v*point.y;pip.transform.localRotation=Quaternion.FromToRotation(Vector3.up,n);pip.transform.localScale=new Vector3(.155f,.024f,.155f);pip.GetComponent<Collider>().enabled=false;pip.GetComponent<Renderer>().sharedMaterial=material;}
        }
    }
    float Range(float min,float max){return min+(float)random.NextDouble()*(max-min);}
    public void Throw(int seed){
        random=new System.Random(seed);Elapsed=0;quiet=0;accumulator=0;nudges=0;Settled=false;
        for(int i=0;i<Count;i++){var b=bodies[i];b.isKinematic=false;b.position=origin+new Vector3(Count==1?0:i==0?-1.7f:1.7f,2.8f+i*.6f,Range(-.8f,.8f));b.rotation=Quaternion.Euler(Range(0,360),Range(0,360),Range(0,360));b.linearVelocity=new Vector3(i==0?Range(1,3):Range(-3,-1),Range(1,3),Range(-1.2f,1.2f));b.angularVelocity=new Vector3(Range(8,20),Range(-18,18),Range(-20,20));b.WakeUp();}
    }
    public void Advance(float dt){accumulator+=Mathf.Min(dt,.15f);while(accumulator>=1f/60){Step();accumulator-=1f/60;}}
    public void Step(){
        if(Settled)return;physics.Simulate(1f/60);Elapsed+=1f/60;
        bool stopped=true,flat=true;foreach(var b in bodies){stopped&=b.IsSleeping()||(b.linearVelocity.sqrMagnitude<.007f&&b.angularVelocity.sqrMagnitude<.007f);flat&=FaceAlignment(b.rotation)>.97f;}
        quiet=stopped?quiet+1f/60:0;
        if(Elapsed>1&&quiet>.45f&&flat){Settled=true;return;}
        // A die balanced on an edge is physically nudged rather than assigned a result.
        if(quiet>.5f&&!flat&&nudges<4){nudges++;quiet=0;foreach(var b in bodies){b.AddForce(Vector3.up*.9f,ForceMode.Impulse);b.AddTorque(new Vector3(.35f,.15f,.29f),ForceMode.Impulse);}}
        if(Elapsed>=6f){
            // Recover an edge/rail balance using its current upper face, never rerolling its value.
            foreach(var b in bodies){Vector3 normal=Normals[0];float best=-2;foreach(var n in Normals){float dot=Vector3.Dot(b.rotation*n,Vector3.up);if(dot>best){best=dot;normal=n;}}
                b.rotation=Quaternion.FromToRotation(b.rotation*normal,Vector3.up)*b.rotation;
                Vector3 local=b.position-origin;b.position=origin+new Vector3(Mathf.Clamp(local.x,-3.3f,3.3f),.5f,Mathf.Clamp(local.z,-2.1f,2.1f));b.linearVelocity=Vector3.zero;b.angularVelocity=Vector3.zero;b.Sleep();}
            Settled=true;
        }
    }
    public static int UpperFace(Quaternion rotation){float best=-2;int result=1;for(int i=0;i<6;i++){float dot=Vector3.Dot(rotation*Normals[i],Vector3.up);if(dot>best){best=dot;result=Values[i];}}return result;}
    public static float FaceAlignment(Quaternion rotation){float best=-2;foreach(var n in Normals)best=Mathf.Max(best,Vector3.Dot(rotation*n,Vector3.up));return best;}
    public Vector3 Position(int die){return bodies[die].position-origin;}
    public Quaternion Rotation(int die){return bodies[die].rotation;}
    public void ApplyResult(Vector3 first,Quaternion firstRotation,Vector3 second,Quaternion secondRotation){
        for(int i=0;i<Count;i++){bodies[i].isKinematic=true;bodies[i].position=origin+(i==0?first:second);bodies[i].rotation=i==0?firstRotation:secondRotation;}Settled=true;
    }
    public Vector3 DieViewport(int die){return camera==null?Vector3.zero:camera.WorldToViewportPoint(bodies[die].position);}
    public Vector3 GroundViewport(int die){Vector3 position=bodies[die].position;position.y=origin.y+.02f;return camera==null?Vector3.zero:camera.WorldToViewportPoint(position);}
    public void Render(bool closeUp=false){
        if(camera==null||Texture==null)return;
        Vector3 midpoint=Vector3.zero;
        foreach(var body in bodies)midpoint+=body.position;
        midpoint/=Count;
        camera.transform.position=midpoint+new Vector3(0,6,-12);
        camera.transform.LookAt(midpoint);

        float extentY=0,extentX=0;
        foreach(var body in bodies){
            Vector3 local=camera.transform.InverseTransformPoint(body.position);
            extentY=Mathf.Max(extentY,Mathf.Abs(local.y));
            extentX=Mathf.Max(extentX,Mathf.Abs(local.x));
        }
        bool closeSingleDie=closeUp&&Count==1;
        float minimum=closeSingleDie?1.34f:Count==1?1.9f:2.5f;
        float vertical=(extentY+.95f)*(closeSingleDie?1.35f:1.95f);
        float horizontal=(extentX+.95f)/(camera.aspect*.92f);
        camera.orthographicSize=Mathf.Max(minimum,Mathf.Max(vertical,horizontal));
        camera.Render();
    }
    public void Dispose(){
        if(camera!=null)camera.targetTexture=null;if(Texture!=null)Texture.Release();
        foreach(var obj in owned)if(obj!=null){if(Application.isPlaying)UnityEngine.Object.Destroy(obj);else UnityEngine.Object.DestroyImmediate(obj);}
        if(root!=null){if(Application.isPlaying)UnityEngine.Object.Destroy(root);else UnityEngine.Object.DestroyImmediate(root);}
#if UNITY_EDITOR
        if(!Application.isPlaying){if(editorPhysics)Physics.simulationMode=previousSimulationMode;return;}
#endif
        if(scene.IsValid()&&scene.isLoaded)SceneManager.UnloadSceneAsync(scene);
    }
}
}
