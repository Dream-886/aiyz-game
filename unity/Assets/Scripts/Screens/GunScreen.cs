using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SweetOnline {
    public static class GunScreen {
        static bool registered;
        public static void Register() { if (registered) return; registered = true; App.Screens["Gun"] = Build; }
        static void Build(RectTransform root) { root.gameObject.AddComponent<GunRuntime>().Init(root); }
        static Transform activeWorldRoot;
        internal static void BeginWorld(Transform screenRoot, string name) {
            var existing = screenRoot.Find("RuntimeWorld");
            if (existing != null) UnityEngine.Object.Destroy(existing.gameObject);
            var go = new GameObject(name + "_RuntimeWorld");
            go.transform.SetParent(screenRoot, false);
            activeWorldRoot = go.transform;
        }
        internal static void Parent(GameObject go) { if (go != null && activeWorldRoot != null) go.transform.SetParent(activeWorldRoot, true); }
        internal static Transform Egg(string name, Vector3 pos) {
            var stage = WorldStage.Ensure(); GameObject go;
            if (stage != null && stage.CharacterRoot != null) go = UnityEngine.Object.Instantiate(stage.CharacterRoot.gameObject);
            else { go = GameObject.CreatePrimitive(PrimitiveType.Sphere); go.transform.localScale = new Vector3(.8f, 1.1f, .8f); }
            go.name = name; go.transform.position = pos; go.SetActive(true);
            if (activeWorldRoot != null) go.transform.SetParent(activeWorldRoot, true);
            Color c = new Color(1f, .55f, .68f); foreach (var r in go.GetComponentsInChildren<Renderer>()) { var m = SweetMat.New(c); if (r != null && m != null) r.material = m; }
            return go.transform;
        }
        internal static GameObject Box(string name, Vector3 pos, Vector3 scale, Color color) { var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name; go.transform.position = pos; go.transform.localScale = scale; if (activeWorldRoot != null) go.transform.SetParent(activeWorldRoot, true); var r = go.GetComponent<Renderer>(); var m = SweetMat.New(color); if (r != null && m != null) r.material = m; return go; }
        internal static void EndWorld() { if (activeWorldRoot != null) { UnityEngine.Object.Destroy(activeWorldRoot.gameObject); activeWorldRoot = null; } }
        internal static void Exit(Camera cam) { if (WorldStage.Instance != null) WorldStage.Instance.gameObject.SetActive(true); if (cam != null) { cam.transform.position = new Vector3(0f,1.2f,-10f); cam.transform.rotation = Quaternion.identity; cam.fieldOfView = 40f; } App.Instance.Show("Mode"); }
        internal static Text Label(RectTransform root, string text, float x, float y, float w, float h, int size) { return UiKit.Label(root, text, x,y,w,h,size, Theme.Ink, TextAnchor.MiddleCenter, true); }

        class GunRuntime : MonoBehaviour {
            RectTransform ui; Camera cam; Transform player; Text hud, hint; readonly List<GameObject> targets = new List<GameObject>(); float left=45f, spawnClock; int score; bool running; Vector3 vel; SweetJoystick stick;
            public void Init(RectTransform root) { ui=root; GunScreen.BeginWorld(root, "Gun"); WorldStage.Ensure().gameObject.SetActive(false); cam=Camera.main; if(cam!=null)cam.fieldOfView=52f; stick=SweetJoystick.Create(root, App.Left+10f, SweetJoystick.BottomY()); BuildWorld(); hud=Label(root,"枪战  ·  45s",App.Left,App.Top,300,42,24); hint=Label(root,"点击射击按钮，击中彩色靶子",App.Left,App.H-68,420,28,15); UiKit.Button(root,"‹ 返回模式",App.Left,App.Top+52,160,44,()=>GunScreen.Exit(cam),false,17); UiKit.CandyButton(root,"射击",App.W-App.Right-190,App.H-116,190,68,Shoot,Theme.Yellow,Theme.YellowShade,Theme.AmberDeep,25); UiKit.Button(root,"开始",App.W-App.Right-190,App.Top+52,190,48,()=>running=true,false,18); running=true; }
            void BuildWorld(){ Box("GunFloor",new Vector3(0,-.1f,0),new Vector3(16,.2f,12),new Color(1f,.86f,.72f)); Box("GunBack",new Vector3(0,1,6),new Vector3(16,2,.3f),new Color(.55f,.75f,.94f)); player=Egg("GunPlayer",new Vector3(0,.75f,-4)); for(int i=0;i<4;i++)SpawnTarget(); }
            void SpawnTarget(){ float x=UnityEngine.Random.Range(-6.3f,6.3f), z=UnityEngine.Random.Range(-1.5f,4.8f); var t=GameObject.CreatePrimitive(UnityEngine.Random.value>.5f?PrimitiveType.Sphere:PrimitiveType.Cube); t.name="Target"; GunScreen.Parent(t); t.transform.position=new Vector3(x,1f,z); t.transform.localScale=Vector3.one*.55f; var r=t.GetComponent<Renderer>(); var m=SweetMat.New(UnityEngine.Random.ColorHSV(.0f,.95f,.65f,1f,.8f,1f)); if(r!=null&&m!=null)r.material=m; targets.Add(t); }
            void OnDestroy(){ GunScreen.EndWorld(); if (WorldStage.Instance != null) WorldStage.Instance.gameObject.SetActive(true); if (cam != null) { cam.fieldOfView = 40f; cam.transform.position = new Vector3(0f, 1.2f, -10f); cam.transform.rotation = Quaternion.identity; } }
            void Update(){ if(!running||player==null)return; left-=Time.deltaTime; spawnClock+=Time.deltaTime; Move(); if(spawnClock>4f&&targets.Count<5){spawnClock=0;SpawnTarget();} if(left<=0)End(); if(hud!=null)hud.text="枪战  ·  "+Mathf.CeilToInt(Mathf.Max(0,left))+"s   得分 "+score; }
            void Move(){float x=Input.GetAxisRaw("Horizontal") + (stick!=null?stick.Value.x:0f); x=Mathf.Clamp(x,-1f,1f); player.position+=new Vector3(x,0,0)*4f*Time.deltaTime; player.position=new Vector3(Mathf.Clamp(player.position.x,-7f,7f),player.position.y,player.position.z);}
            void Shoot(){ if(!running)return; GameObject best=null; float dist=99f; foreach(var t in targets)if(t!=null&&t.transform.position.z>player.position.z&&Mathf.Abs(t.transform.position.x-player.position.x)<1.8f&&Vector3.Distance(t.transform.position,player.position)<9f&&Vector3.Distance(t.transform.position,player.position)<dist){best=t;dist=Vector3.Distance(t.transform.position,player.position);} if(best!=null){targets.Remove(best);Destroy(best);score++;SpawnTarget();if(hint!=null)hint.text="命中！继续瞄准前方靶子";}else if(hint!=null)hint.text="没有命中，调整位置再射击";}
            void End(){running=false; if(hint!=null)hint.text="枪战结束，得分 "+score; UiKit.Panel(ui,(App.W-460)/2,220,460,220,Color.white,Theme.Pink2,24,3); UiKit.Label(ui,"枪战结算",(App.W-400)/2,245,400,42,28,Theme.Ink,TextAnchor.MiddleCenter,true); UiKit.Label(ui,"得分："+score,(App.W-400)/2,295,400,32,20,Theme.Pink2,TextAnchor.MiddleCenter,true); UiKit.Button(ui,"再来一局",(App.W-400)/2,345,190,54,()=>App.Instance.Show("Gun"),true,18); UiKit.Button(ui,"返回模式",(App.W-400)/2+210,345,190,54,()=>GunScreen.Exit(cam),false,18);}
        }
    }
}
