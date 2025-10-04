// CheckSceneManager.cs
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// 管理 Check 场景：根据 VN 传入的 id 激活对应的 ButtonPanel、切换背景、绑定按钮打开 RulesPanel 等。
/// 特性：
/// - 如果 panels 列表为空，会在 Start() 时自动扫描场景中所有挂有 PanelEntry 的组件并注册（自动化）
/// - 打开 panel 时会把该 panel 提到 Canvas 顶层，确保不会被背景或其他 UI 覆盖
/// - 绑定普通按钮时会读取其 PanelItem.ruleSprite 并打开 RulesPanel 显示照片
/// </summary>
[DisallowMultipleComponent]
public class CheckSceneManager : MonoBehaviour
{
    [Header("Scene References")]
    [Tooltip("场景主背景 Image（全屏），会在打开 panel 时确保放到最底层")]
    public Image mainBackgroundImage;

    [Tooltip("可在 Inspector 里手动列出 PanelEntry（可不填，空则会自动扫描场景）")]
    public List<PanelEntry> panels = new List<PanelEntry>();

    [Header("RulesPanel（用于展示照片/大图）")]
    public GameObject rulesPanel;     // RulesPanel 整体 (初始应为 inactive)
    public Image rulesImage;          // RulesPanel 中用于展示照片的 Image
    public Button rulesBackButton;    // RulesPanel 的返回按钮（回到对应的 ButtonPanel）

    [Header("Debug")]
    public bool logDebug = true;

    private PanelEntry activeEntry = null;
    private const string PLAYERPREF_KEY = "VN_CHECK_PANEL";

    void Start()
    {
        // 自动注册场景中所有 PanelEntry（仅当 Inspector panels 为空时）
        AutoRegisterPanelEntriesIfNeeded();

        // 隐藏全部 buttonPanel（保护性操作），隐藏 rulesPanel
        foreach (var p in panels)
        {
            if (p == null) continue;
            if (p.buttonPanel != null) p.buttonPanel.SetActive(false);
        }

        if (rulesPanel != null) rulesPanel.SetActive(false);

        // 读取 VN 传入的 panel id
        string panelKey = PlayerPrefs.GetString(PLAYERPREF_KEY, "");
        if (string.IsNullOrEmpty(panelKey))
        {
            if (logDebug) Debug.LogWarning("[CheckSceneManager] 未发现 VN 传入的 VN_CHECK_PANEL；场景将保持初始状态。");
            return;
        }

        if (logDebug) Debug.Log($"[CheckSceneManager] 收到 VN_CHECK_PANEL = '{panelKey}'，准备激活对应 panel。");

        ActivatePanelById(panelKey);

        // 绑定 rulesBackButton
        if (rulesBackButton != null)
        {
            rulesBackButton.onClick.RemoveAllListeners();
            rulesBackButton.onClick.AddListener(OnRulesBackClicked);
        }
        else if (logDebug)
        {
            Debug.LogWarning("[CheckSceneManager] rulesBackButton 未绑定，请在 Inspector 指定。");
        }
    }

    /// <summary>
    /// 自动扫描场景中挂有 PanelEntry 的组件并填充 panels 列表（仅在 panels 为空时执行）
    /// </summary>
    void AutoRegisterPanelEntriesIfNeeded()
    {
        if (panels != null && panels.Count > 0) return;

        var found = FindObjectsOfType<PanelEntry>(true);
        if (found != null && found.Length > 0)
        {
            panels = new List<PanelEntry>(found);
            if (logDebug) Debug.Log($"[CheckSceneManager] 自动注册 {panels.Count} 个 PanelEntry。");
        }
        else
        {
            if (logDebug) Debug.LogWarning("[CheckSceneManager] 未在场景中发现任何 PanelEntry（请手动在 Inspector 填充 panels 或在 ButtonPanel 上挂 PanelEntry）。");
        }
    }

    /// <summary>
    /// 激活对应 id 的 buttonPanel，并绑定其内部按钮
    /// </summary>
    public void ActivatePanelById(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            Debug.LogWarning("[CheckSceneManager] ActivatePanelById 收到空 id，忽略。");
            return;
        }

        // 先查找 panels 列表
        var entry = panels.FirstOrDefault(x => x != null && x.id == id);

        // 如果列表中未找到，尝试在场景中再次查找（防止 Inspector 未配置）
        if (entry == null)
        {
            var all = FindObjectsOfType<PanelEntry>(true);
            entry = all.FirstOrDefault(x => x != null && x.id == id);
            if (entry != null && !panels.Contains(entry))
            {
                panels.Add(entry);
                if (logDebug) Debug.Log($"[CheckSceneManager] 动态将 PanelEntry '{id}' 加入 panels 列表。");
            }
        }

        if (entry == null)
        {
            Debug.LogWarning($"[CheckSceneManager] 找不到 id 为 '{id}' 的 PanelEntry。请检查 id 是否和 Excel speakingContent 一致（大小写敏感）。");
            return;
        }

        // 关掉旧的 panel（保留背景）
        if (activeEntry != null && activeEntry.buttonPanel != null)
        {
            activeEntry.buttonPanel.SetActive(false);
        }

        activeEntry = entry;

        // 切换背景图（如果设置了）
        if (mainBackgroundImage != null)
        {
            if (entry.bgSprite != null)
            {
                mainBackgroundImage.sprite = entry.bgSprite;
            }
            else if (logDebug)
            {
                Debug.LogWarning($"[CheckSceneManager] entry.bgSprite 为 null: {entry.id}");
            }
        }

        // 打开对应的 buttonPanel 并确保其在 Canvas 顶层
        if (entry.buttonPanel != null)
        {
            entry.buttonPanel.SetActive(true);

            // 把 mainBackgroundImage 放到最底层（如果在同一 Canvas 下）
            if (mainBackgroundImage != null && mainBackgroundImage.transform.parent == entry.buttonPanel.transform.parent)
            {
                mainBackgroundImage.transform.SetAsFirstSibling();
            }

            // 把 rulesPanel（如果存在）也放到最顶层位置（inactive 时不影响渲染）
            if (rulesPanel != null)
            {
                rulesPanel.transform.SetAsLastSibling();
            }

            // 把当前 buttonPanel 放到最顶层，保证不会被其它 UI 覆盖
            entry.buttonPanel.transform.SetAsLastSibling();
        }

        // 绑定 Abort 按钮（返回主场景）
        if (entry.abortButton != null)
        {
            entry.abortButton.onClick.RemoveAllListeners();
            entry.abortButton.onClick.AddListener(AbortCheckAndReturnToVN);
            entry.abortButton.interactable = true;
        }
        else if (logDebug)
        {
            Debug.LogWarning($"[CheckSceneManager] PanelEntry '{entry.id}' 没有绑定 abortButton。请在 Inspector 中设置。");
        }

        // 绑定 panel 内部所有普通按钮（排除 abort）
        var btns = entry.buttonPanel.GetComponentsInChildren<Button>(true);
        foreach (var b in btns)
        {
            if (b == null) continue;
            if (entry.abortButton != null && b == entry.abortButton) continue; // 跳过 abort

            var item = b.GetComponent<PanelItem>();
            if (item == null)
            {
                // 忽略没有 PanelItem 的 Button（可以通过 Inspector 手动指定）
                if (logDebug) Debug.Log($"[CheckSceneManager] Button '{b.name}' 未找到 PanelItem 组件，已跳过绑定。");
                continue;
            }

            // 避免闭包问题：先缓存要使用的 Sprite
            var spriteToShow = item.ruleSprite;

            b.onClick.RemoveAllListeners();
            b.onClick.AddListener(() =>
            {
                OpenRulesPanelWithSprite(spriteToShow);
            });

            b.interactable = true;
        }

        if (logDebug) Debug.Log($"[CheckSceneManager] 已激活 Panel '{entry.id}' 并绑定内部按钮（count = {btns.Length}）。");
    }

    /// <summary>
    /// 打开 RulesPanel 来展示照片（photo）
    /// </summary>
    public void OpenRulesPanelWithSprite(Sprite photo)
    {
        if (rulesPanel == null || rulesImage == null)
        {
            Debug.LogError("[CheckSceneManager] rulesPanel 或 rulesImage 未绑定。");
            return;
        }

        // 隐藏当前 buttonPanel（保留背景）
        if (activeEntry != null && activeEntry.buttonPanel != null)
        {
            activeEntry.buttonPanel.SetActive(false);
        }

        // 设置图片并显示 rulesPanel
        rulesImage.sprite = photo;
        rulesPanel.SetActive(true);

        // 把 rulesPanel 放到最顶层，保证显示并接收交互
        rulesPanel.transform.SetAsLastSibling();

        if (logDebug) Debug.Log("[CheckSceneManager] 打开 RulesPanel，显示图片：" + (photo ? photo.name : "null"));
    }

    /// <summary>
    /// RulesPanel 的返回按钮：回到刚才的 buttonPanel
    /// </summary>
    public void OnRulesBackClicked()
    {
        if (rulesPanel != null) rulesPanel.SetActive(false);
        if (activeEntry != null && activeEntry.buttonPanel != null)
        {
            activeEntry.buttonPanel.SetActive(true);
            // 恢复 buttonPanel 到顶层以确保可交互
            activeEntry.buttonPanel.transform.SetAsLastSibling();
        }

        if (logDebug) Debug.Log("[CheckSceneManager] 关闭 RulesPanel，返回 ButtonPanel。");
    }

    /// <summary>
    /// 中止 check：返回主场景并由 VN 恢复（VN 在进入 check 前已保存 pendingData）
    /// </summary>
    public void AbortCheckAndReturnToVN()
    {
        // 清掉 playerpref
        PlayerPrefs.DeleteKey(PLAYERPREF_KEY);
        PlayerPrefs.Save();

        if (logDebug) Debug.Log("[CheckSceneManager] 用户中止 Check，返回主场景。");

        // 直接返回主场景，VN.Manager.Start 会读取 GameManager.Instance.pendingData 并恢复进度
        SceneManager.LoadScene(Constants.GAME_SCENE);
    }
}
