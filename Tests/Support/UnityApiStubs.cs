using System;
using System.Collections;
namespace UnityEngine {
 public class Object { public static T FindObjectOfType<T>() { return default(T); } }
 public class Component : Object { public Transform transform; public GameObject gameObject; }
 public class MonoBehaviour : Component { public object StartCoroutine(IEnumerator routine) { return null; } }
 public class GameObject : Object { public int layer; public Transform transform; public GameObject(string n, params Type[] t) {} public void SetActive(bool b) {} public T GetComponent<T>() { return default(T); } }
 public class Transform : Component { public Transform parent; public void SetParent(Transform t, bool b) {} }
 public class RectTransform : Transform { public Vector2 sizeDelta, anchorMin, anchorMax, offsetMin, offsetMax; }
 public struct Vector2 { public float x,y; public Vector2(float x, float y) { this.x=x; this.y=y; } public static Vector2 zero,one; }
 public struct Color { public Color(float a,float b,float c,float d) {} }
 public class Font {}
 public enum TextAnchor { MiddleCenter }
 public class SerializeField : Attribute {}
 public static class Canvas { public static void ForceUpdateCanvases() {} }
 public static class Debug { public static void LogWarning(object m) {} }
 public static class JsonUtility {
  public static Func<string,object> Decoder;
  public static string ToJson(object o) { return "{}"; }
  public static T FromJson<T>(string s) { return (T)Decoder(s); }
 }
}
namespace UnityEngine.Events { public delegate void UnityAction(); }
namespace UnityEngine.UI {
 public class Graphic : UnityEngine.Component { public UnityEngine.Color color; public bool raycastTarget; public UnityEngine.RectTransform rectTransform; }
 public class Text : Graphic { public string text; public bool supportRichText,resizeTextForBestFit; public int fontSize,resizeTextMinSize,resizeTextMaxSize; public float preferredHeight; public UnityEngine.Font font; public UnityEngine.TextAnchor alignment; }
 public class Button : UnityEngine.Component { public bool interactable; public Graphic targetGraphic; public ClickEvent onClick=new ClickEvent(); public class ClickEvent { public void AddListener(UnityEngine.Events.UnityAction a) {} } }
 public class InputField : UnityEngine.Component { public bool interactable; public string text; public Text textComponent; public int characterLimit; public LineType lineType; public enum LineType { MultiLineNewline } }
 public class ScrollRect : UnityEngine.Component { public float verticalNormalizedPosition; }
 public class Image : Graphic {}
 public class HorizontalLayoutGroup : UnityEngine.Component { public float spacing; public bool childControlWidth,childControlHeight,childForceExpandWidth,childForceExpandHeight; }
}
namespace UnityEngine.Networking {
 public class UploadHandlerRaw { public UploadHandlerRaw(byte[] b) {} }
 public class DownloadHandlerBuffer { public string text="response"; }
 public class UnityWebRequest : IDisposable {
  public enum Result { Success,ConnectionError,ProtocolError,DataProcessingError }
  public static Result NextResult=Result.Success;
  public Result result; public UploadHandlerRaw uploadHandler; public DownloadHandlerBuffer downloadHandler; public int timeout;
  public UnityWebRequest(string url,string verb) { result=NextResult; }
  public void SetRequestHeader(string a,string b) {} public object SendWebRequest() { return null; } public void Dispose() {}
 }
}
public static class GlobalState { public static string CurrentUsername; public static string answerOfLab2="192.168.1.100"; }
public class UIManager : UnityEngine.MonoBehaviour { public UnityEngine.UI.Text promptText; public void ShowPrompt(string s) {} }
public static class Exp2ApiChecks {
 static void Check(bool ok,string message) { if(!ok)throw new Exception(message); }
 public static int Run() {
  int checks=0;
  GlobalState.CurrentUsername="alice"; Exp2Session.Reset("alice");
  foreach(var result in new[]{UnityEngine.Networking.UnityWebRequest.Result.ConnectionError,UnityEngine.Networking.UnityWebRequest.Result.ProtocolError,UnityEngine.Networking.UnityWebRequest.Result.DataProcessingError}) {
   UnityEngine.Networking.UnityWebRequest.NextResult=result;
   Exp2Api.Response response=null;
   var run=Exp2Api.Post("record-experiment-time","startTime",null,r=>response=r);
   Check(run.MoveNext()&&Exp2Session.IsSaving,"Must lock while waiting"); checks++;
   while(run.MoveNext()){}
   Check(response!=null&&!response.Succeeded&&!Exp2Session.IsSaving&&!Exp2Session.Started,"Failure cannot mark started"); checks++;
  }
  UnityEngine.Networking.UnityWebRequest.NextResult=UnityEngine.Networking.UnityWebRequest.Result.Success;
  foreach(var scenario in new[]{"error","bad","success"}) {
   UnityEngine.JsonUtility.Decoder=s=>scenario=="bad"?null:new Exp2Api.Response{status=scenario,message="test"};
   Exp2Api.Response response=null;
   var run=Exp2Api.Post("record-step-time",null,"tcp S",r=>response=r);
   while(run.MoveNext()){}
   Check(response.Succeeded==(scenario=="success")&&!Exp2Session.IsSaving,"Check business response, not only HTTP"); checks++;
  }
  var first=Exp2Api.Post("record-step-time",null,"tcp S",r=>{}); first.MoveNext();
  Exp2Api.Response busy=null;
  var second=Exp2Api.Post("record-step-time",null,"tcp S",r=>busy=r); while(second.MoveNext()){}
  Check(busy!=null&&!busy.Succeeded&&Exp2Session.IsSaving,"Busy rejection must not unlock an in-flight request");checks++;
  ((IDisposable)first).Dispose();
  Check(!Exp2Session.IsSaving,"Cancelling a coroutine releases the lock");checks++;
  GlobalState.CurrentUsername=null;
  Exp2Api.Response noUser=null;
  var absent=Exp2Api.Post("record-step-time",null,"tcp S",r=>noUser=r);while(absent.MoveNext()){}
  Check(noUser!=null&&!noUser.Succeeded&&!Exp2Session.IsSaving,"Missing username must not send");checks++;
  return checks;
 }
}
