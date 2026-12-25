using UnityEngine;
using UnityEngine.UI;

namespace SweetOnline {
    public static class ParkourScreen {
        static bool registered;
        public static void Register(){if(registered)return;registered=true;App.Screens["Parkour"]=Build;}
        static void Build(RectTransform root){root.gameObject.AddComponent<ParkourRuntime>().Init(root);}
        class ParkourRuntime:MonoBehaviour{
            RectTransform ui;Camera cam;Transform player;Text hud,hint;float distance,left=60f,speed=4f,vy,laneCd;int lane=1;bool running=true,dead;GameObject obstacle;SweetJoystick stick;
            public void Init(RectTransform r){ui=r;WorldStage.Ensure().gameObject.SetActive(false);cam=Camera.main;if(cam!=null)cam.fieldOfView=52; stick=SweetJoystick.Create(r, App.Left+10f, SweetJoystick.BottomY()); BuildWorld();hud=UiKit.Label(r,"酷跑  ·  60s",App.Left,App.Top,360,42,24,Theme.Ink,TextAnchor.MiddleCenter,true);hint=UiKit.Label(r,"左右移动换道，跳跃躲过障碍",App.Left,App.H-68,440,28,15,Theme.Ink,TextAnchor.MiddleCenter);UiKit.Button(r,"‹ 返回模式",App.Left,App.Top+52,160,44,()=>GunScreen.Exit(cam),false,17);UiKit.CandyButton(r,"跳跃",App.W-App.Right-190,App.H-116,190,68,Jump,Theme.Yellow,Theme.YellowShade,Theme.AmberDeep,25);}
            void BuildWorld(){GunScreen.Box("ParkourFloor",new Vector3(0,-.1f,0),new Vector3(9,.2f,36),new Color(1f,.86f,.72f));for(int i=0;i<3;i++)GunScreen.Box("Lane"+i,new Vector3((i-1)*2.2f,.03f,0),new Vector3(1.8f,.04f,36),new Color(.75f,.88f,1f));player=GunScreen.Egg("Runner",new Vector3(0,.75f,-10));SpawnObstacle();}
            void SpawnObstacle(){if(obstacle!=null)Destroy(obstacle);obstacle=GunScreen.Box("RunnerObstacle",new Vector3((lane-1)*2.2f,.45f,UnityEngine.Random.Range(-1f,6f)),new Vector3(1.2f,.9f,1.2f),new Color(1f,.42f,.55f));}
            void Update(){if(dead)return;left-=Time.deltaTime;distance+=speed*Time.deltaTime;speed=Mathf.Min(8f,4f+distance*.025f);Move();if(obstacle!=null){obstacle.transform.position+=Vector3.back*speed*Time.deltaTime;if(obstacle.transform.position.z<-12){SpawnObstacle();}if(Mathf.Abs(obstacle.transform.position.x-player.position.x)<.75f&&Mathf.Abs(obstacle.transform.position.z-player.position.z)<.8f&&player.position.y<1.35f)End();}if(left<=0)End();if(hud!=null)hud.text="酷跑  ·  "+Mathf.CeilToInt(Mathf.Max(0,left))+"s   距离 "+Mathf.FloorToInt(distance)+"m";}
            void Move(){laneCd-=Time.deltaTime;float x=Input.GetAxisRaw("Horizontal") + (stick!=null?stick.Value.x:0f);if(laneCd<=0f&&Mathf.Abs(x)>.5f){int next=lane;if(x>0f&&lane<2)next=lane+1;else if(x<0f&&lane>0)next=lane-1;if(next!=lane){lane=next;laneCd=.28f;player.position=new Vector3((lane-1)*2.2f,player.position.y,player.position.z);}}if(player.position.y>.75f){vy-=12f*Time.deltaTime;player.position+=Vector3.up*vy*Time.deltaTime;if(player.position.y<=.75f){player.position=new Vector3(player.position.x,.75f,player.position.z);vy=0;}}}
            void Jump(){if(player!=null&&player.position.y<=.76f)vy=6f;}
            void End(){dead=true;if(hint!=null)hint.text="酷跑结束，距离 "+Mathf.FloorToInt(distance)+"m";UiKit.Panel(ui,(App.W-500)/2,220,500,220,Color.white,Theme.Purple,24,3);UiKit.Label(ui,"酷跑结算",(App.W-440)/2,245,440,42,28,Theme.Ink,TextAnchor.MiddleCenter,true);UiKit.Label(ui,"距离："+Mathf.FloorToInt(distance)+"m",(App.W-440)/2,295,440,32,20,Theme.Purple,TextAnchor.MiddleCenter,true);UiKit.Button(ui,"再来一局",(App.W-400)/2,345,190,54,()=>App.Instance.Show("Parkour"),true,18);UiKit.Button(ui,"返回模式",(App.W-400)/2+210,345,190,54,()=>GunScreen.Exit(cam),false,18);}
        }
    }
}
