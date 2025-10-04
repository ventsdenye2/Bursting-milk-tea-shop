// CheckSceneManager.cs
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

[System.Serializable]
public class PanelEntry : MonoBehaviour
{
    [Tooltip("唯一 id，和 Excel 中 speakingContent 字符串一致")]
    public string id;                 // 比如 "check_a"、"check_shop" 等，必须唯一
    public GameObject buttonPanel;    // 该 id 对应的 ButtonPanel（包含多个交互按钮和 Abort 按钮）
    public Sprite bgSprite;           // 该 ButtonPanel 的背景图片（场景主 BG）
    public Button abortButton;        // 该 ButtonPanel 的中止 check 按钮（返回主场景）
}