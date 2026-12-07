using UnityEngine;
using UnityEngine.UI;

public class TipExp4 : MonoBehaviour
{
    public Button hintButton;    // 提示按钮
    public GameObject hintPanel; // 提示Panel

    private void Start()
    {
        // 绑定提示按钮的点击事件
        hintButton.onClick.AddListener(OnHintButtonClicked);

        // 初始化时隐藏提示Panel
        hintPanel.SetActive(false);
    }

    private void OnHintButtonClicked()
    {
        Exp4Session.EnsureUser(GlobalState.CurrentUsername);

        // 未开始实验或正在保存时不允许记录提示
        string blocked = Exp4Session.HintBlockReason();
        if (blocked != null)
        {
            Exp4Api.ShowPrompt(blocked);
            return;
        }

        // 已完成实验时只查看提示，不重复保存记录
        if (Exp4Session.Completed)
        {
            hintPanel.SetActive(true);
            return;
        }

        hintButton.interactable = false;
        StartCoroutine(Exp4Api.Post("record-experiment-time", "hintClickTime", null, response =>
        {
            hintButton.interactable = true;
            if (response.Succeeded) hintPanel.SetActive(true);
            else Exp4Api.ShowPrompt("提示记录未保存。" + response.message + "\n请再次点击提示按钮重试。");
        }));
    }
}
