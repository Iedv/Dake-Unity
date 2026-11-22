using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class SQLInjectionSimulator : MonoBehaviour
{
    public InputField inputField;
    public Button queryButton;
    public Text resultText;

    internal event Action<IReadOnlyList<(string Employee, string Rating)>, string> QueryCompleted;
    internal event Action DataReset;
    private readonly Exp3SqlSandbox sandbox = new Exp3SqlSandbox();
    public int AchievementCount => sandbox.AchievementCount;
    public string LastQuery { get; private set; }

    private void Start()
    {
        inputField.contentType = InputField.ContentType.Standard;
        inputField.characterLimit = 4096;
        resultText.supportRichText = false;
        queryButton.onClick.AddListener(OnQueryButtonClicked);
    }

    private void OnDestroy()
    {
        queryButton.onClick.RemoveListener(OnQueryButtonClicked);
    }

    private void OnQueryButtonClicked()
    {
        LastQuery = Exp3SqlSandbox.BuildQuery(inputField.text);
        Exp3SqlSandbox.Result result = sandbox.Execute(LastQuery);
        resultText.text = result.Message;
        QueryCompleted?.Invoke(result.Rows, result.Message);
        if (result.Success && (result.Rows.Count > 1 || result.DataChanged))
            StartCoroutine(SendStepTime());
    }

    public void ResetData()
    {
        sandbox.Reset();
        inputField.text = string.Empty;
        LastQuery = string.Empty;
        DataReset?.Invoke();
        const string message = "已恢复初始的 5 条记录与 grades 表。已解锁的成就保留，可重新查询。";
        resultText.text = message;
        QueryCompleted?.Invoke(new List<(string Employee, string Rating)>(), message);
    }

    [Serializable]
    private sealed class StepRecord
    {
        public string username;
        public string experimentId = "模拟sql注入攻击";
        public string stepName = "sql injection";
    }

    private IEnumerator SendStepTime()
    {
        string json = JsonUtility.ToJson(new StepRecord { username = GlobalState.CurrentUsername });
        using (var request = new UnityWebRequest("http://localhost:8081/api/record-step-time", "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success)
                Debug.LogWarning("实验步骤记录未发送成功：" + request.error);
        }
    }
}