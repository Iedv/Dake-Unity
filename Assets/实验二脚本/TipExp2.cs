using UnityEngine;
using UnityEngine.UI;

public class TipExp2 : MonoBehaviour
{
    public Button hintButton;
    public GameObject hintPanel;

    private void Start()
    {
        hintButton.onClick.AddListener(OnHintButtonClicked);
        hintPanel.SetActive(false);
    }

    private void OnHintButtonClicked()
    {
        Exp2Session.EnsureUser(GlobalState.CurrentUsername);
        if (Exp2Session.IsSaving) { Exp2Api.ShowPrompt("正在保存，请稍候。"); return; }
        if (!Exp2Session.Started) { Exp2Api.ShowPrompt("请先进入操作页面并开始实验。"); return; }
        if (Exp2Session.Completed) { hintPanel.SetActive(true); return; }
        hintButton.interactable = false;
        StartCoroutine(Exp2Api.Post("record-experiment-time", "hintClickTime", null, response =>
        {
            hintButton.interactable = true;
            if (response.Succeeded) hintPanel.SetActive(true);
            else Exp2Api.ShowPrompt("提示记录未保存。" + response.message + "\n请再次点击提示按钮重试。");
        }));
    }
}
