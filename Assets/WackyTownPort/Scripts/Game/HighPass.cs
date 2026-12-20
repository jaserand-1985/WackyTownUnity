using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using WackyTown.Driving;
using WackyTown.Town;
using static WackyTown.Game.HighlandHeights;
using static WackyTown.Town.HighRoute;

namespace WackyTown.Game
{
    public sealed class HighPass : IDisposable
    {
        readonly TownLayout layout;
        readonly Terrain[] land=new Terrain[Bands*2];
        readonly TerrainData[] heights=new TerrainData[Bands*2];
        readonly TerrainCollider[] ground=new TerrainCollider[Bands*2];
        readonly Mesh[] horizon=new Mesh[Bands];
        readonly float[,] grid=new float[Width,Width];
        readonly byte[] bytes=new byte[Bytes];
        readonly bool keepAll;
        // Two nearby bands per driver. Release surplus pages when a race or pursuit ends.
        const int CacheLimit=4;
        readonly Stack<(Terrain tile,TerrainData data)> spare=new Stack<(Terrain,TerrainData)>(CacheLimit);
        readonly bool[] wanted=new bool[Bands],urgent=new bool[Bands];
        readonly int[] progress=new int[Bands];
        const int Strips=8,Rows=Cells/Strips,Stages=2*(Strips+1);
        // Adjacent strips overlap by one sample to include the last edge of the 513-row grid.
        readonly float[,] strip=new float[Rows+1,Width];
        int preparedFrame=-1,gridPage=-1;
        public double ReadMs,UploadMs,SyncMs,ConnectMs;
        static double Clock()=>Time.realtimeSinceStartupAsDouble*1000;
        bool disposing;
        readonly string source;
        TerrainLayer layer;
        Material surface;
        HighArt art;
        bool shown=true, warned;
        public int ActiveBands {get;private set;}
        public int Loads {get;private set;}
        public int Evictions {get;private set;}
        public int DiskPages {get;private set;}
        public int PagesCreated {get;private set;}
        public int PagesReleased {get;private set;}
        public int SpareCount => spare.Count;
        public int HorizonCount { get { int n=0; for(int i=0;i<Bands;i++) if(horizon[i]!=null) n++; return n; } }
        public bool IsLoaded(int i)=>i>=0 && i<Bands && progress[i]==Stages;
        public int ActiveColliders
        {
            get { int count=0; foreach(var c in ground) if(c!=null && c.enabled) count++; return count; }
        }

        public HighPass(TownLayout town,bool resident=false)
        {
            layout=town;
            keepAll=resident;
            if(!Application.isEditor && Application.platform==RuntimePlatform.WindowsPlayer)
                source=Application.streamingAssetsPath;
            layout.HighGround=Surface;
        }

        public float Height(double x,double s)=>HighlandHeights.Height(x,s);
        TownGround Surface(double x,double z)
        {
            double s=-z;
            double h=s<Start?0:Bridge(s)&&Math.Abs(x-X(s))<=Rail?Y(s):Height(x,s);
            return new TownGround(h,Road(x,s)?"road":"grass");
        }
        public void Build(TownBuilder builder)
        {
            layer=new TerrainLayer{name="Highland",diffuseTexture=Texture2D.whiteTexture};
            surface=new Material(Resources.Load<Shader>("ValleyLandscape"));
            surface.SetFloat("_Alpine",2);
            for(int i=0;i<Bands;i++)
            {
                if(keepAll) Load(i);
                else horizon[i]=Distant(i);
            }
            if(keepAll) Link();
            else for(int i=0;i<CacheLimit;i++) spare.Push(CreatePage());
            art=new HighArt(this,builder);
        }

        // Lightweight distant silhouettes use the same world-space shader. Edge skirts cover LOD transitions.
        static Mesh Distant(int band)
        {
            const int n=128,stride=n+1,rows=n+3;
            var vertices=new Vector3[rows*stride];
            var triangles=new int[(rows-1)*n*6];
            int k=0;
            for(int j=0;j<rows;j++)
            {
                int s=Start+band*Length+Mathf.Clamp(j-1,0,n)*(Length/n);
                var row=new Row(s);
                for(int i=0;i<=n;i++)
                {
                    int a=j*stride+i;
                    float x=-344+i*(688f/n);
                    float skirt=j==0 || j==rows-1?28:0;
                    vertices[a]=new Vector3(x,row.Sample(x)-skirt,s);
                    if(i==n || j==rows-1) continue;
                    triangles[k++]=a;triangles[k++]=a+stride;triangles[k++]=a+1;
                    triangles[k++]=a+1;triangles[k++]=a+stride;triangles[k++]=a+stride+1;
                }
            }
            var mesh=new Mesh{name="Skyline distant "+band,vertices=vertices,triangles=triangles};
            mesh.RecalculateNormals();
            mesh.UploadMeshData(true);
            return mesh;
        }

        // Collider objects live in NativeRide's private physics scene. No duplicate default-world collision.
        internal void Attach(Transform root)
        {
            for(int i=0;i<ground.Length;i++)
            {
                var go=new GameObject("Skyline collision "+i);
                go.layer=NativeRide.DeckLayer;
                go.transform.SetParent(root,false);
                go.transform.position=Origin(i);
                var collider=ground[i]=go.AddComponent<TerrainCollider>();
                collider.enabled=false;
                if(land[i]!=null) Connect(i);
            }
        }
        internal void Detach()
        {
            for(int i=0;i<ground.Length;i++)
            {
                if(ground[i]!=null){ground[i].enabled=false;ground[i].terrainData=null;}
                ground[i]=null;
            }
        }
        static Vector3 Origin(int i)=>new Vector3(-344+344*(i%2),0,Start+Length*(i/2));
        void Connect(int i)
        {
            var c=ground[i];
            if(c==null) return;
            c.terrainData=land[i].terrainData;
            c.enabled=true;
        }
        void ReadGrid(int band,int half)
        {
            if(source!=null)
            {
                try
                {
                    using var f=File.OpenRead(Path.Combine(source,FileName(band,half)));
                    if(f.Length!=Bytes) throw new IOException("Skyline page has the wrong length");
                    int offset=0;
                    while(offset<Bytes)
                    {
                        int read=f.Read(bytes,offset,Bytes-offset);
                        if(read==0) throw new EndOfStreamException();
                        offset+=read;
                    }
                    Buffer.BlockCopy(bytes,0,grid,0,Bytes);
                    DiskPages++;
                    return;
                }
                catch(IOException e)
                {
                    if(!warned) Debug.LogWarning("Regenerating missing Skyline heights. "+e.Message);
                    warned=true;
                }
            }
            Fill(band,half,grid);
        }
        // Allocate native heightmaps, layer textures and components once, outside the driving loop.
        (Terrain,TerrainData) CreatePage()
        {
            var data=new TerrainData{name="Skyline page",heightmapResolution=Width};
            data.size=new Vector3(344,768,Length);
            data.alphamapResolution=16;
            data.baseMapResolution=16;
            data.terrainLayers=new[]{layer};
            var go=new GameObject(data.name);
            go.SetActive(false);
            var terrain=go.AddComponent<Terrain>();
            terrain.allowAutoConnect=false;
            terrain.terrainData=data;
            terrain.drawInstanced=false;
            terrain.heightmapPixelError=1;
            terrain.basemapDistance=4800;
            terrain.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
            terrain.materialTemplate=surface;
            PagesCreated++;
            return (terrain,data);
        }
        // Prepare inactive pages ahead of the car. The distant mesh stays visible until both halves
        // are ready. Fast travel and cars already within the safety margin always finish before PhysX.
        bool Load(int band,bool now=true,bool priority=false)
        {
            if(!now && preparedFrame==Time.frameCount) return false;
            preparedFrame=Time.frameCount;
            int firstStep=progress[band];
            double began=Clock();
            while(progress[band]<Stages)
            {
                // Never stack a costly heightmap sync on top of a strip upload. A requested
                // destination may get a second strip if the first finished within budget.
                if(!now && progress[band]!=firstStep && (!priority || progress[band]-firstStep>=2 ||
                    progress[band]%(Strips+1)==Strips || progress[band]%(Strips+1)==0 || Clock()-began>=3.6))
                    return false;
                int step=progress[band]++;
                int half=step/(Strips+1),i=2*band+half;
                int part=step%(Strips+1);
                double t0=Clock();
                if(part<Strips)
                {
                    // Another car may have jumped to a different page since our previous strip.
                    if(gridPage!=i){ReadGrid(band,half);gridPage=i;}
                    if(part==0)
                    {
                        var (t,data)=spare.Count>0?spare.Pop():CreatePage();
                        heights[i]=data;
                        land[i]=t;
                        t.transform.position=Origin(i);
                    }
                    double t1=Clock();
                    ReadMs+=t1-t0;
                    if(now)
                    {
                        heights[i].SetHeightsDelayLOD(0,0,grid);
                        progress[band]=step-part+Strips;
                    }
                    else
                    {
                        int first=part*Rows;
                        Buffer.BlockCopy(grid,first*Width*sizeof(float),strip,0,strip.Length*sizeof(float));
                        heights[i].SetHeightsDelayLOD(0,first,strip);
                    }
                    UploadMs+=Clock()-t1;
                }
                else
                {
                    heights[i].SyncHeightmap();
                    SyncMs+=Clock()-t0;
                }
            }
            double start=Clock();
            for(int i=band*2;i<band*2+2;i++)
            {
                land[i].enabled=shown;
                land[i].gameObject.SetActive(true);
                Connect(i);
            }
            ConnectMs+=Clock()-start;
            ActiveBands++;
            Loads++;
            return true;
        }
        void ReleasePage(Terrain tile,TerrainData data)
        {
            // Either scene object can be gone before TownView.OnDestroy.
            if(tile!=null) EastValley.Free(tile.gameObject);
            if(data!=null) PagesReleased++;
            EastValley.Free(data);
        }
        void Drop(int band)
        {
            for(int i=band*2;i<band*2+2;i++)
            {
                var t=land[i];
                if(ground[i]!=null){ground[i].enabled=false;ground[i].terrainData=null;}
                if(t!=null)
                {
                    t.SetNeighbors(null,null,null,null);
                    t.gameObject.SetActive(false);
                }
                if(!disposing && t!=null && spare.Count<CacheLimit) spare.Push((t,heights[i]));
                else ReleasePage(t,heights[i]);
                heights[i]=null;
                land[i]=null;
            }
            if(IsLoaded(band)){ActiveBands--;Evictions++;}
            progress[band]=0;
        }
        void Link()
        {
            for(int i=0;i<land.Length;i++)
                if(IsLoaded(i/2)) land[i].SetNeighbors(i%2==1?land[i-1]:null,
                    IsLoaded(i/2+1)?land[i+2]:null,i%2==0?land[i+1]:null,IsLoaded(i/2-1)?land[i-2]:null);
        }

        int destination=-1;
        public void CancelTravel()=>destination=-1;

        // Keep the departure road resident while the requested road is prepared. A new
        // request replaces the old one. Normal residency releases abandoned work.
        public bool PrepareTravel(int north)
        {
            destination=Mathf.Clamp((north-Start)/Length,0,Bands-1);
            if(!IsLoaded(destination))
            {
                if(!Load(destination,false,true)) return false;
                Link();
            }
            int left=destination*2;
            return ground[left]!=null && ground[left].enabled &&
                ground[left+1]!=null && ground[left+1].enabled;
        }

        // Mark every active racer and police car before physics. The wider exit radius prevents
        // a driver turning back on the load boundary from repeatedly rebuilding the same pages.
        public void UpdateResidents(IReadOnlyList<Car> cars)
        {
            if(cars==null) CancelTravel();
            if(keepAll) return;
            int ahead=ScenicGraphics.ActiveTier=="low"?180:ScenicGraphics.ActiveTier=="medium"?260:380;
            bool changed=false;
            for(int b=0;b<Bands;b++)
            {
                bool loaded=IsLoaded(b);
                int margin=ahead+(progress[b]>0?90:0);
                double nearest=double.PositiveInfinity;
                bool incoming=false;
                int start=Start+b*Length;
                for(int j=0;cars!=null && j<cars.Count;j++)
                {
                    var car=cars[j];
                    double s=-car.Pos.Z;
                    if(Math.Abs(car.Pos.X)>400) continue;
                    double distance=Math.Max(start-s,s-start-Length);
                    nearest=Math.Min(nearest,distance);
                    // Only extend the approach side. The 90 m release buffer absorbs braking.
                    double approach=s<start?-car.Vel.Z:car.Vel.Z;
                    if(approach>22 && distance<=ahead+Math.Min(90,(approach-22)*2.5)) incoming=true;
                }
                wanted[b]=b==destination || nearest<=margin || incoming;
                urgent[b]=nearest<=100;
                if(progress[b]>0 && !wanted[b]){Drop(b);changed|=loaded;}
            }
            // Even reverse travel and large teleports recycle departing tiles first.
            for(int b=0;b<Bands;b++)
                if(wanted[b] && !IsLoaded(b) && (urgent[b] || b!=destination)) changed|=Load(b,urgent[b]);
            if(changed) Link();
        }
        public void Draw(Material plush,bool visible,float seconds=0,float north=0)
        {
            if(shown!=visible)
            {
                shown=visible;
                if(!visible) UpdateResidents(null);
                foreach(var t in land) if(t!=null) t.enabled=visible;
            }
            if(visible && !keepAll)
            {
                for(int i=0;i<Bands;i++)
                    if(!IsLoaded(i) && Math.Abs(north-(Start+Length*i+Length/2))<4900+Length/2)
                        Graphics.DrawMesh(horizon[i],Matrix4x4.identity,surface,0);
            }
            art.Draw(plush,visible,seconds,north);
        }
        public void Honk(float time,float north)=>art?.Honk(time,north);
        public int Hunt(float dt,float time,Vector3 car,Vector3 forward,float speed)=>art?.Hunt(dt,time,car,forward,speed)??0;
        public void ResetGhosts()=>art?.ResetGhosts();
        public void Dispose()
        {
            if(disposing) return;
            disposing=true;
            layout.HighGround=null;
            while(spare.Count>0)
            {
                var page=spare.Pop();
                ReleasePage(page.tile,page.data);
            }
            Detach();
            art?.Dispose();
            for(int i=0;i<Bands;i++)
            {
                if(heights[2*i]!=null || heights[2*i+1]!=null) Drop(i);
                if(horizon[i]!=null) EastValley.Free(horizon[i]);
            }
            EastValley.Free(surface);
            EastValley.Free(layer);
        }
    }
}
