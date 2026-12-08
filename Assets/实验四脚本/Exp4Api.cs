using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public static class Exp4Api
{
    public static string BaseUrl = "http://localhost:8081";

    [Serializable]
    private class Request
    {
        public string username;
        public string experimentId = Exp4Session.ExperimentId;
        public string experimentType = "timing";
        public string timeType;
        public string stepName;
    }

    [Serializable]
    public class Response
    {
        public string status;
        public string message;
        public string experimentState;

        public bool Succeeded
        {
            get { return status == "success"; }
        }
    }

    public static IEnumerator Post(string path, string timeType, string stepName, Action<Response> finished)
    {
        Exp4Session.EnsureUser(GlobalState.CurrentUsername);
        if (Exp4Session.IsSaving)
        {
            finished(Failure("另一个操作正在保存，请稍候再试。"));
            yield break;
        }
        if (string.IsNullOrWhiteSpace(GlobalState.CurrentUsername))
        {
            finished(Failure("请先登录。"));
            yield break;
        }

        var data = new Request
        {
            username = GlobalState.CurrentUsername,
            timeType = timeType,
            stepName = stepName
        };
        Exp4Session.IsSaving = true;
        try
        {
            using (var request = new UnityWebRequest(BaseUrl.TrimEnd('/') + "/api/" + path, "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(data)));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.timeout = 15;
                yield return request.SendWebRequest();

                if (GlobalState.CurrentUsername != data.username) yield break;

                Response response;
                if (request.result != UnityWebRequest.Result.Success)
                {
                    response = Failure("未能确认记录已保存，请检查后端连接后重试。");
                }
                else
                {
                    try
                    {
                        response = JsonUtility.FromJson<Response>(request.downloadHandler.text);
                    }
                    catch (Exception)
                    {
                        response = null;
                    }
                    if (response == null || (response.status != "success" && response.status != "error"))
                        response = Failure("服务器返回了无法识别的结果，请重试。");
                    else if (!response.Succeeded && string.IsNullOrEmpty(response.message))
                        response.message = "服务器未保存记录，请重试。";
                }
                finished(response);
            }
        }
        finally
        {
            Exp4Session.IsSaving = false;
        }
    }

    public static void ShowPrompt(string message)
    {
        var manager = UnityEngine.Object.FindObjectOfType<UIManager>();
        if (manager != null)
        {
            manager.promptText.resizeTextForBestFit = true;
            manager.promptText.resizeTextMinSize = 24;
            manager.promptText.resizeTextMaxSize = 40;
            manager.promptText.supportRichText = false;
            manager.ShowPrompt(message);
        }
        else Debug.LogWarning(message);
    }

    private static Response Failure(string message)
    {
        return new Response { status = "error", message = message };
    }
}
