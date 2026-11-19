// TEST ONLY: fake Unity API. Does not validate native rendering, physics, navigation or GameView.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Globalization;
namespace UnityEngine {
public class UnityException:Exception {public UnityException(string s):base(s){}}
public class Object {
 public string name=""; internal bool destroyed;
 internal static List<Object> registry=new List<Object>();
 public Object(){registry.Add(this);}
 public static void Destroy(Object o){DestroyImmediate(o);}
 public static void DestroyImmediate(Object o) {if(o==null||o.destroyed)return;o.destroyed=true;
  if(o is GameObject g) {foreach(var c in g.components.ToArray())DestroyImmediate(c);foreach(var t in g.transform.children.ToArray())DestroyImmediate(t.gameObject);g.transform.parent?.children.Remove(g.transform);}
 }
}
public struct Vector2Int {public int x,y;public Vector2Int(int x,int y){this.x=x;this.y=y;}public static Vector2Int operator+(Vector2Int a,Vector2Int b)=>new Vector2Int(a.x+b.x,a.y+b.y);}
public struct Vector2 {public static Vector2 zero=>default;public static Vector2 one=>new Vector2(1,1);public static Vector2 right=>new Vector2(1,0);public static Vector2 up=>new Vector2(0,1);public float x,y;public Vector2(float x,float y){this.x=x;this.y=y;}public float sqrMagnitude=>x*x+y*y;public Vector2 normalized=>sqrMagnitude>1e-10f?new Vector2(x/(float)Math.Sqrt(sqrMagnitude),y/(float)Math.Sqrt(sqrMagnitude)):new Vector2();public string ToString(string f)=>"("+x.ToString(f,CultureInfo.InvariantCulture)+","+y.ToString(f,CultureInfo.InvariantCulture)+")";}
public struct Vector3 {public static Vector3 zero=>default;public static Vector3 Min(Vector3 a,Vector3 b)=>new Vector3(Math.Min(a.x,b.x),Math.Min(a.y,b.y),Math.Min(a.z,b.z));public static Vector3 Max(Vector3 a,Vector3 b)=>new Vector3(Math.Max(a.x,b.x),Math.Max(a.y,b.y),Math.Max(a.z,b.z));
 public float x,y,z;public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
 public static Vector3 up=>new Vector3(0,1,0);public static Vector3 down=>-up;public static Vector3 right=>new Vector3(1,0,0);public static Vector3 left=>-right;public static Vector3 forward=>new Vector3(0,0,1);public static Vector3 back=>-forward;
 public static Vector3 operator+(Vector3 a,Vector3 b)=>new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);
 public static Vector3 operator-(Vector3 a,Vector3 b)=>new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);
 public static Vector3 operator-(Vector3 a)=>new Vector3(-a.x,-a.y,-a.z);
 public static Vector3 operator*(Vector3 a,float b)=>new Vector3(a.x*b,a.y*b,a.z*b);
 public float sqrMagnitude=>x*x+y*y+z*z;public float magnitude=>(float)Math.Sqrt(sqrMagnitude);public Vector3 normalized=>magnitude>1e-10f?this*(1f/magnitude):new Vector3();
 public static Vector3 Cross(Vector3 a,Vector3 b)=>new Vector3(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);
 public static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z;
 public string ToString(string f)=>"("+x.ToString(f,CultureInfo.InvariantCulture)+","+y.ToString(f,CultureInfo.InvariantCulture)+","+z.ToString(f,CultureInfo.InvariantCulture)+")";
}
public struct Quaternion {public static Quaternion LookRotation(Vector3 v)=>new Quaternion();public static Quaternion Euler(float x,float y,float z)=>new Quaternion();}
public struct Color32 {public byte r,g,b,a;public Color32(byte r,byte g,byte b,byte a){this.r=r;this.g=g;this.b=b;this.a=a;}}
public struct Color {public float r,g,b,a;public static Color white=>new Color(1,1,1,1);public Color(float r,float g,float b,float a=1){this.r=r;this.g=g;this.b=b;this.a=a;}public static implicit operator Color(Color32 c)=>new Color{r=c.r/255f,g=c.g/255f,b=c.b/255f,a=c.a/255f};}
public static class Mathf {public static float Abs(float v)=>Math.Abs(v);public static int Min(int a,int b)=>Math.Min(a,b);public static int Clamp(int v,int a,int b)=>Math.Max(a,Math.Min(b,v));public static int FloorToInt(float x)=>(int)Math.Floor(x);}
public class Component:Object {public T GetComponent<T>() where T:Component=>gameObject.GetComponent<T>();public GameObject gameObject;public Transform transform=>gameObject.transform;}
public class Transform:Component {public Transform parent;internal List<Transform> children=new List<Transform>();public Vector3 position,localScale;public Vector3 lossyScale=>localScale;public Vector3 localPosition {get=>position;set=>position=value;}public void SetParent(Transform p,bool keep){parent?.children.Remove(this);parent=p;p?.children.Add(this);}public void SetPositionAndRotation(Vector3 p,Quaternion q){position=p;}}
public enum PrimitiveType {Cube}
public class MonoBehaviour:Component { public bool isActiveAndEnabled=>gameObject.activeInHierarchy; }
public enum RuntimeInitializeLoadType {SubsystemRegistration}
public class RuntimeInitializeOnLoadMethodAttribute:Attribute {public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t){}}
public class RequireComponent:Attribute {public RequireComponent(Type t){}}
public class GameObject:Object {
 internal List<Component> components=new List<Component>();public Transform transform;public int layer;public bool activeInHierarchy=>activeSelf && (transform.parent==null || transform.parent.gameObject.activeInHierarchy);public bool activeSelf=true;
 public GameObject(string name){this.name=name;transform=new Transform{gameObject=this,localScale=new Vector3(1,1,1)};components.Add(transform);}
 public T AddComponent<T>() where T:Component,new(){var c=new T{gameObject=this};components.Add(c);return c;}
 public T GetComponent<T>() where T:Component=>components.OfType<T>().FirstOrDefault(c=>!c.destroyed);
 public T[] GetComponentsInChildren<T>() where T:Component {var r=components.OfType<T>().Where(c=>!c.destroyed).ToList();foreach(var c in transform.children)if(!c.gameObject.destroyed)r.AddRange(c.gameObject.GetComponentsInChildren<T>());return r.ToArray();}
 public void SetActive(bool active){activeSelf=active;}
 public static GameObject CreatePrimitive(PrimitiveType t){var g=new GameObject(t.ToString());g.AddComponent<BoxCollider>();g.AddComponent<MeshFilter>();g.AddComponent<MeshRenderer>();return g;}
}
public enum LightType { Point }
public enum LightShadows { None, Hard, Soft }
public class Light:Component
{
 public bool enabled=true;
 public bool isActiveAndEnabled=>enabled && gameObject.activeInHierarchy;
 public LightType type;
 public LightShadows shadows;
 public Color color;
 public float range,intensity,shadowStrength,shadowNearPlane,shadowBias,shadowNormalBias;
}
public class Collider:Component {public bool enabled=true;}
public class BoxCollider:Collider {public Vector3 size=new Vector3(1,1,1);public bool isTrigger;}
public class MeshFilter:Component {public Mesh sharedMesh;}
public class MaterialPropertyBlock {public void SetTexture(int id,Texture value){} public void SetVector(int id,Vector4 value){}public void SetColor(int i,Color c){}}
 public class DefaultExecutionOrder:Attribute {public DefaultExecutionOrder(int order){}}
 public class Renderer:Component {public Material sharedMaterial;public void GetPropertyBlock(MaterialPropertyBlock b){}public void SetPropertyBlock(MaterialPropertyBlock b){}}
 public class MeshRenderer:Renderer {public uint renderingLayerMask=1u;public bool enabled=true,receiveShadows;public Rendering.ShadowCastingMode shadowCastingMode;}
public class Mesh:Object {public void Clear(){vertices=null;triangles=null;}public void SetVertices(List<Vector3> p){vertices=p.ToArray();}public void SetColors(List<Color32> c){}public void SetTriangles(List<int> t,int i){triangles=t.ToArray();}public Vector3[] vertices,normals;public Vector2[] uv;public int[] triangles;public void RecalculateBounds(){}public void RecalculateNormals(){}public void UploadMeshData(bool free){}}
public struct Vector4 {public static bool operator ==(Vector4 a,Vector4 b)=>a.Equals(b);public static bool operator !=(Vector4 a,Vector4 b)=>!a.Equals(b);public override bool Equals(object o)=>o is Vector4 v && x==v.x&&y==v.y&&z==v.z&&w==v.w;public override int GetHashCode()=>x.GetHashCode();public float x,y,z,w;public Vector4(float x,float y,float z,float w){this.x=x;this.y=y;this.z=z;this.w=w;}}
public class Shader:Object {
 public static readonly Dictionary<string,float> Globals=new Dictionary<string,float>();
 public static void SetGlobalFloat(string n,float f){Globals[n]=f;}public static void SetGlobalVector(string n,Vector4 v){}public static void SetGlobalTexture(string n,Texture2D t){}
 public static int PropertyToID(string n)=>n.GetHashCode();
public bool isSupported=>true;static Dictionary<string,Shader> shaders=new Dictionary<string,Shader>();public static Shader Find(string n){if(!shaders.ContainsKey(n))shaders[n]=new Shader{name=n};return shaders[n];}}
public class Material:Object {public int FindPass(string n)=>n=="ShadowCaster"?0:-1;public bool HasProperty(int n)=>true;public Color GetColor(int n)=>Color.white;public int renderQueue;public void SetTexture(string n,Texture2D t){}public void SetFloat(string n,float f){}public void EnableKeyword(string n){}public Texture2D mainTexture;public Material(Shader s){}public bool HasProperty(string n)=>true;public void SetColor(string n,Color c){}}
public enum TextureFormat {RGB24,RGBA32}
public enum TextureWrapMode {Clamp,Repeat}
public enum FilterMode {Bilinear,Point,Trilinear}
public enum RenderTextureFormat {ARGB32}
public enum RenderTextureReadWrite {Linear}
public class RenderTexture:Object {public static RenderTexture active;public static RenderTexture GetTemporary(int w,int h,int d,RenderTextureFormat f,RenderTextureReadWrite r)=>new RenderTexture();public static void ReleaseTemporary(RenderTexture t){DestroyImmediate(t);}}
public static class Graphics {public static void Blit(Texture2D t,RenderTexture r,Vector2 s,Vector2 o){}}
public class Texture:Object {}
public class Texture2D:Texture {public int width,height;public bool isReadable=true;Color32[] pixels;public TextureWrapMode wrapMode;public FilterMode filterMode;public int anisoLevel;public Texture2D(int w,int h,TextureFormat f,bool mip,bool linear=false){width=w;height=h;}public Color[] GetPixels(int x=0,int y=0,int w=124,int h=124){var r=new Color[w*h];for(int row=18;row<h-18;row++)for(int col=45;col<79;col++)r[row*w+col]=new Color(1,1,1,1);return r;}public void ReadPixels(Rect r,int x,int y){}public void SetPixels(Color[] p){}public void SetPixels32(Color32[] p){pixels=p;}public void Apply(bool mip=true,bool free=false){}public byte[] EncodeToPNG(){using(var s=new MemoryStream()){var head=System.Text.Encoding.ASCII.GetBytes("P6\n"+width+" "+height+"\n255\n");s.Write(head,0,head.Length);for(int y=height-1;y>=0;y--)for(int x=0;x<width;x++){var c=pixels[y*width+x];s.WriteByte(c.r);s.WriteByte(c.g);s.WriteByte(c.b);}return s.ToArray();}}}
public static class ImageConversion {public static bool LoadImage(Texture2D t,byte[] b)=>false;}
public enum ScaleMode {ScaleToFit}
public static class GUI {public static void DrawTexture(Rect r,Texture2D t,ScaleMode s){}}
public static class Resources {public static bool HideActorShader,HidePilotShader,HidePropsShader,HideDynamicShader,HideLightingShader;public static T[] FindObjectsOfTypeAll<T>() where T:Object=>Object.registry.OfType<T>().Where(o=>!o.destroyed).ToArray();public static T Load<T>(string name) where T:Object {if(HideActorShader&&name=="HellSchoolActorShadowCaster")return null;if(HidePilotShader&&name.StartsWith("HellSchoolShadowPilot"))return null;if(HideLightingShader&&name.EndsWith("Lighting"))return null;if(HideDynamicShader&&name=="HellSchoolDynamic")return null;if(HidePropsShader&&name=="HellSchoolProps")return null;return Shader.Find(name) as T;}}
public static class Debug {public static void Log(string s){Console.WriteLine(s);}public static void LogError(string s){Console.WriteLine(s);}public static void LogWarning(string s){Console.WriteLine(s);}}
public static class Time {public static int frameCount=>0;public static float unscaledDeltaTime=>0;}
public static class Application {public static bool isPlaying=false;public static string dataPath=>Path.GetFullPath("Assets");public static string unityVersion=>"NOT UNITY - Mono compatibility host";}
public static class SystemInfo {public static string operatingSystem=>Environment.OSVersion.ToString();public static string processorType=>"Host CPU";public static string graphicsDeviceName=>"NO GPU - compatibility host";public static Rendering.GraphicsDeviceType graphicsDeviceType=>Rendering.GraphicsDeviceType.Null;}
public struct Rect {public Rect(float x,float y,float w,float h){}}
public enum CameraClearFlags {SolidColor}
public class Camera:Component {public CameraClearFlags clearFlags;public Color backgroundColor;public float nearClipPlane,farClipPlane,aspect,fieldOfView;public static float HorizontalToVerticalFieldOfView(float f,float a)=>f;}
}
namespace UnityEngine.Rendering {public enum ShadowCastingMode {Off,ShadowsOnly}public enum GraphicsDeviceType {Null}public enum RenderQueue {AlphaTest=2450}}
namespace UnityEngine.Rendering
{
 public static class GraphicsSettings
 {
  public static Object currentRenderPipeline=new Universal.UniversalRenderPipelineAsset();
 }
}
namespace UnityEngine.Rendering.Universal
{
 public enum LightRenderingMode { PerPixel }
 public class UniversalRenderPipelineAsset:Object
 {
  public LightRenderingMode additionalLightsRenderingMode=LightRenderingMode.PerPixel;
  public bool supportsAdditionalLightShadows=true,supportsSoftShadows=true,useRenderingLayers=true;
 }
 public class UniversalAdditionalLightData:Component
 {
  public bool usePipelineSettings, customShadowLayers;
  public uint renderingLayers, shadowRenderingLayers;
 }
 public static class LightExtensions
 {
  public static UniversalAdditionalLightData GetUniversalAdditionalLightData(this Light light)
  { return light.gameObject.AddComponent<UniversalAdditionalLightData>(); }
 }
}
namespace UnityEditor {
public static class EditorApplication {public static Action update;}
public static class UnityStats {public static int drawCalls=>0;}
public static class ShaderUtil {public static bool ShaderHasError(UnityEngine.Shader shader)=>false;}
public class EditorWindow {public static T GetWindow<T>(string s) where T:new()=>new T();}
public static class EditorGUI {public static void BeginChangeCheck(){}public static bool EndChangeCheck()=>false;}
public enum MessageType {Info}
public static class EditorGUILayout {
public static int IntPopup(string label,int value,string[] names,int[] values)=>value;
public static string TextField(string label,string value)=>value;
public static bool Toggle(string label,bool value)=>value;
public static void HelpBox(string s,MessageType t){}
}
public static class GUILayout {public static int Toolbar(int i,string[] s)=>i;public static bool Button(string s)=>false;}
public static class GUILayoutUtility {public static UnityEngine.Rect GetAspectRect(float a)=>new UnityEngine.Rect();}
public class MenuItem:Attribute {public MenuItem(string path){}}
public class PreviewRenderUtility {public UnityEngine.Camera camera=new UnityEngine.GameObject("Camera").AddComponent<UnityEngine.Camera>();public void AddSingleGO(UnityEngine.GameObject o){}public void BeginStaticPreview(UnityEngine.Rect r){}public void Render(bool a,bool b){}public UnityEngine.Texture2D EndStaticPreview(){throw new NotSupportedException();}public void Cleanup(){}}
}
namespace TaninSokuJigoku {
public class HellEnemyHealth:UnityEngine.MonoBehaviour,IHellDamageReceiver {public void ReceiveDamage(float d,bool h,UnityEngine.Vector3 p){}}
public class HellStudentSpriteVisual:UnityEngine.MonoBehaviour {public bool TryGetPrefectFingertip(out UnityEngine.Vector3 p){p=new UnityEngine.Vector3();return false;}}
public static class HellRevolverBallistics {public const float HeadMultiplier=2;}
}
