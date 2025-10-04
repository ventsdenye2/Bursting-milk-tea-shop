using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using System;
using TMPro;
using UnityEngine.SceneManagement;

public class MiniGameManager : MonoBehaviour
{
    private bool hasPlayed10sWarning = false;

    public enum Ingredient
    {
        // 杯子类型（占位在 Ingredient 中方便绑定按钮）
        Cup_UShape,
        Cup_Medium, // 原来的“杯子”改名为中杯
        Cup_Large,

        // 基底与配料
        Milk, OolongTea, Soda,
        Cocoa, Jelly, Pearl, Syrup, // Syrup 用来控制糖度（不再作为单纯的 topping）
        Strawberry, Mango, Taro, IceSlush, Peach,

        // 冰块单独作为按钮
        Ice
    }

    public enum BaseType { None, Milk, OolongTea, Soda }

    public enum CupSize { UShape, Medium, Large }

    public enum SugarLevel { None = 0, Half = 1, Full = 2 }
    public enum IceLevel { Unset = 0, Less = 1, Normal = 2 }

    [System.Serializable]
    public class IngredientButtonBinder
    {
        public string displayNameCN;
        public Button button;
        public Ingredient ingredient;
        public AudioClip sfx;
    }

    [System.Serializable]
    public class Order
    {
        public string displayName;
        public BaseType baseType;
        public List<Ingredient> toppings;
        public CupSize cupSize = CupSize.Medium;
        public SugarLevel sugarLevel = SugarLevel.None;
        public IceLevel iceLevel = IceLevel.Unset;
    }

    [Header("FrontPanel 按钮")]
    public List<IngredientButtonBinder> frontButtons;

    [Header("BackPanel 按钮")]
    public List<IngredientButtonBinder> backButtons;

    [Header("UI 文本")]
    public TextMeshProUGUI orderText;
    public TextMeshProUGUI currentText;
    public TextMeshProUGUI resultText;
    public TextMeshProUGUI countdownText;

    [Header("确认按钮")]
    public Button confirmButton;

    [Header("重置按钮")]
    public Button resetButton;

    [Header("面板切换按钮")]
    public Button togglePanelButton;

    [Header("面板引用")]
    public GameObject frontPanel;
    public GameObject backPanel;

    [Header("音效")]
    public AudioClip confirmClip;

    // 状态
    private bool cupSelected = false;
    private CupSize selectedCup = CupSize.Medium;
    private BaseType currentBase = BaseType.None;
    private readonly List<Ingredient> currentToppings = new List<Ingredient>();
    private SugarLevel currentSugar = SugarLevel.None;
    private IceLevel currentIce = IceLevel.Unset;

    private Order currentOrder;

    private bool isGameActive = true;
    private float timeRemaining = 30f;
    private bool isHeartbeatPlaying = false;

    private Coroutine blockCoroutine = null;

    private void Start()
    {
        ResetCurrentDrink();
        BindAllButtons();
        ApplyInteractableRules();

        if (PlayerData.Instance == null)
        {
            Debug.LogError("PlayerData.Instance 未初始化！");
            return;
        }
        string orderContent = PlayerData.Instance.orderContent;
        timeRemaining = PlayerData.Instance.timeLimit > 0 ? PlayerData.Instance.timeLimit : 30f;

        UpdateCountdownText();

        if (!string.IsNullOrEmpty(orderContent) && orderContent.Contains("+"))
        {
            currentOrder = ParseOrderFromString(orderContent);
        }
        else if (!string.IsNullOrEmpty(orderContent))
        {
            orderText.text = $"订单：{orderContent}";
            currentOrder = GenerateDefaultOrder();
        }
        else
        {
            currentOrder = GenerateDefaultOrder();
            Debug.LogWarning("没有检测到订单，已生成默认订单：" + currentOrder.displayName);
        }

        if (currentOrder != null && orderText != null)
            orderText.text = $"订单：{currentOrder.displayName}";

        isGameActive = true;
    }

    private Order ParseOrderFromString(string orderString)
    {
        // 简单解析：保留向后兼容性；如果解析不到杯/糖/冰则使用默认值
        var parts = orderString.Split('+', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Trim()).ToArray();
        Order order = new Order();
        order.toppings = new List<Ingredient>();
        order.cupSize = CupSize.Medium;
        order.sugarLevel = SugarLevel.None;
        order.iceLevel = IceLevel.Unset;

        // 尝试查找已知 token（基底、配料、杯型、糖度、冰）
        foreach (var p in parts)
        {
            // 尝试基底
            if (Enum.TryParse(p, true, out Ingredient maybeIng) && IsBase(maybeIng))
            {
                order.baseType = ToBase(maybeIng);
                continue;
            }
            // 尝试杯型关键字（中文/英文可能）
            if (p.Contains("中杯") || p.Contains("Medium") || p.Contains("中"))
            {
                order.cupSize = CupSize.Medium;
                continue;
            }
            if (p.Contains("U形") || p.Contains("U杯") || p.Contains("UShape"))
            {
                order.cupSize = CupSize.UShape;
                continue;
            }
            if (p.Contains("大杯") || p.Contains("Large") || p.Contains("大"))
            {
                order.cupSize = CupSize.Large;
                continue;
            }
            // 糖度关键词
            if (p.Contains("半糖") || p.Contains("Half"))
            {
                order.sugarLevel = SugarLevel.Half;
                continue;
            }
            if (p.Contains("全糖") || p.Contains("Full"))
            {
                order.sugarLevel = SugarLevel.Full;
                continue;
            }
            if (p.Contains("不含糖") || p.Contains("无糖") || p.Contains("None"))
            {
                order.sugarLevel = SugarLevel.None;
                continue;
            }
            // 冰块
            if (p.Contains("少冰") || p.Contains("Less"))
            {
                order.iceLevel = IceLevel.Less;
                continue;
            }
            if (p.Contains("正常冰") || p.Contains("Normal"))
            {
                order.iceLevel = IceLevel.Normal;
                continue;
            }

            // 其余尝试为配料
            if (Enum.TryParse(p, true, out Ingredient toppingIng))
            {
                // 如果是 Syrup 单独转为糖度（简单处理：若出现 Syrup 则视为 Full）
                if (toppingIng == Ingredient.Syrup)
                {
                    order.sugarLevel = SugarLevel.Full;
                }
                else if (toppingIng == Ingredient.Ice)
                {
                    order.iceLevel = IceLevel.Normal;
                }
                else
                {
                    order.toppings.Add(toppingIng);
                }
            }
            else
            {
                Debug.LogWarning($"无法识别订单项：{p}");
            }
        }

        var toppingNames = order.toppings.Select(ToCN).ToList();
        string cupStr = ToCN(order.cupSize);
        string sugarStr = ToCN(order.sugarLevel);
        string iceStr = order.iceLevel == IceLevel.Unset ? "" : $" + {ToCN(order.iceLevel)}";
        order.displayName = $"{cupStr} + {ToCN(order.baseType)} + {string.Join(" + ", toppingNames)} + {sugarStr}{(string.IsNullOrEmpty(iceStr) ? "" : iceStr)}";
        return order;
    }

    private Order GenerateDefaultOrder()
    {
        return new Order
        {
            cupSize = CupSize.Medium,
            baseType = BaseType.Milk,
            toppings = new List<Ingredient> { Ingredient.Pearl },
            sugarLevel = SugarLevel.Half,
            iceLevel = IceLevel.Normal,
            displayName = $"{ToCN(CupSize.Medium)} + 奶 + 珍珠 + 半糖 + 正常冰"
        };
    }

    private void BindAllButtons()
    {
        foreach (var b in frontButtons) BindOne(b);
        foreach (var b in backButtons) BindOne(b);

        if (confirmButton != null)
        {
            confirmButton.onClick.RemoveAllListeners();
            confirmButton.onClick.AddListener(OnConfirmClicked);
            confirmButton.interactable = false;
        }

        if (resetButton != null)
        {
            resetButton.onClick.RemoveAllListeners();
            resetButton.onClick.AddListener(OnResetClicked);
        }

        if (togglePanelButton != null)
        {
            togglePanelButton.onClick.RemoveAllListeners();
            togglePanelButton.onClick.AddListener(TogglePanels);
        }
    }

    private void BindOne(IngredientButtonBinder binder)
    {
        if (binder?.button == null) return;
        binder.button.onClick.RemoveAllListeners();
        binder.button.onClick.AddListener(() => OnIngredientPressed(binder));
    }

    private void OnIngredientPressed(IngredientButtonBinder binder)
    {
        if (binder == null) return;
        var ing = binder.ingredient;

        // 先执行交互（逻辑）——处理不同类型
        if (IsCupIngredient(ing))
        {
            if (cupSelected)
            {
                ShowTip("已经选择过杯子了～");
                MiniGameAudio.Instance?.PlayError();
            }
            else
            {
                cupSelected = true;
                selectedCup = ToCupSize(ing);
                PlaySfx(binder);
                ShowTip($"已选：{ToCN(selectedCup)}");
                UpdateCurrentText();
            }
            // 点击后暂时屏蔽 1 秒其他配料按钮（确认/重置仍可）
            StartBlockCoroutineOnce();
            ApplyInteractableRules();
            return;
        }

        // 冰块特殊处理：循环 Less <-> Normal（从 Unset 开始）
        if (ing == Ingredient.Ice)
        {
            if (!cupSelected)
            {
                ShowTip("请先选择杯子！");
                MiniGameAudio.Instance?.PlayError();
                return;
            }
            // cycle: Unset -> Less -> Normal -> Less ...
            if (currentIce == IceLevel.Unset || currentIce == IceLevel.Normal)
                currentIce = IceLevel.Less;
            else if (currentIce == IceLevel.Less)
                currentIce = IceLevel.Normal;

            PlaySfx(binder);
            ShowTip($"冰量：{ToCN(currentIce)}");
            UpdateCurrentText();
            StartBlockCoroutineOnce();
            return;
        }

        // 糖度用 Syrup 按钮控制：None -> Half -> Full -> None ...
        if (ing == Ingredient.Syrup)
        {
            if (!cupSelected)
            {
                ShowTip("请先选择杯子！");
                MiniGameAudio.Instance?.PlayError();
                return;
            }
            // cycle
            if (currentSugar == SugarLevel.None) currentSugar = SugarLevel.Half;
            else if (currentSugar == SugarLevel.Half) currentSugar = SugarLevel.Full;
            else currentSugar = SugarLevel.None;

            PlaySfx(binder);
            ShowTip($"糖度：{ToCN(currentSugar)}");
            UpdateCurrentText();
            StartBlockCoroutineOnce();
            return;
        }

        // 其它配料与基底
        if (!cupSelected)
        {
            ShowTip("请先选择杯子！");
            MiniGameAudio.Instance?.PlayError();
            return;
        }

        if (IsBase(ing))
        {
            if (currentBase != BaseType.None)
            {
                ShowTip("基底已选择，不能重复选择。");
                MiniGameAudio.Instance?.PlayError();
                return;
            }
            currentBase = ToBase(ing);
            PlaySfx(binder);
            ShowTip($"基底已选：{ToCN(currentBase)}");
            ApplyInteractableRules();
            UpdateCurrentText();
            StartBlockCoroutineOnce();
            return;
        }

        // 普通 topping：不能重复
        if (currentToppings.Contains(ing))
        {
            ShowTip($"已添加过 {ToCN(ing)}");
            MiniGameAudio.Instance?.PlayError();
            return;
        }

        currentToppings.Add(ing);
        PlaySfx(binder);
        UpdateCurrentText();
        confirmButton.interactable = true;
        StartBlockCoroutineOnce();
    }

    private void StartBlockCoroutineOnce()
    {
        if (blockCoroutine != null)
        {
            StopCoroutine(blockCoroutine);
            blockCoroutine = null;
        }
        blockCoroutine = StartCoroutine(TemporarilyBlockOtherIngredientButtons(1f));
    }

    private IEnumerator TemporarilyBlockOtherIngredientButtons(float seconds)
    {
        // 使所有配料按钮（front/back）不可交互，确认/重置除外
        foreach (var b in AllBinders())
        {
            if (b?.button == null) continue;
            if (b.button == confirmButton || b.button == resetButton) continue;
            b.button.interactable = false;
        }
        // 确认和重置保持原状态（不强行关闭）
        yield return new WaitForSeconds(seconds);
        blockCoroutine = null;
        // 恢复交互规则
        ApplyInteractableRules();
    }

    private void OnConfirmClicked()
    {
        if (currentOrder == null)
        {
            ShowTip("当前没有有效订单！");
            return;
        }

        var result = EvaluateOrder();
        if (resultText != null)
            resultText.text = result;

        // 如果完全匹配 -> 成功并结束
        if (result == "✔ 完全匹配！制作成功～")
        {
            MiniGameAudio.Instance.PlaySFX(confirmClip);
            EndGame();
            return;
        }

        // 新增：如果 *只有糖度不同*，也应该像成功一样结束（但进入 secret 支线）
        if (IsOnlySugarDifferent(currentOrder))
        {
            // 保留当前 resultText（会显示糖度错误），也播放确认音并结束
            MiniGameAudio.Instance.PlaySFX(confirmClip);
            EndGame();
            return;
        }

        // 保留之前的特殊判定（历史兼容）：缺少特调糖浆也可以作为特殊分支（若你需要）
        if (result == "缺少：特调糖浆。")
        {
            MiniGameAudio.Instance.PlaySFXgetSTHClip();
            EndGame();
            return;
        }

        // 其它错误只播放错误音，不结束（允许玩家继续修改）
        MiniGameAudio.Instance?.PlayError();
    }

    private void OnResetClicked()
    {
        ResetCurrentDrink();
        ApplyInteractableRules();
        UpdateCurrentText();
        ShowTip("已重置当前制作");
    }

    private void ApplyInteractableRules()
    {
        // 先禁用全部，再根据状态恢复可用项
        SetAllInteractable(false);

        // 始终允许切换面板按钮
        if (togglePanelButton != null) togglePanelButton.interactable = true;

        if (!cupSelected)
        {
            // 仅允许杯子按钮
            foreach (var binder in AllBinders())
            {
                if (IsCupIngredient(binder.ingredient))
                {
                    if (binder.button) binder.button.interactable = true;
                }
            }
            confirmButton.interactable = false;
            return;
        }

        // 已选杯子后：允许基底、配料、糖、冰、并允许确认（如果至少有基底或规则允许）
        foreach (var binder in AllBinders())
        {
            if (binder.button == null) continue;
            // 确认/重置 保留外部设置（不要覆盖）
            if (binder.button == confirmButton || binder.button == resetButton) continue;

            // 只禁用 cup 按钮（因为已选），其余允许点击
            if (IsCupIngredient(binder.ingredient))
            {
                binder.button.interactable = false;
                continue;
            }

            // 基底允许（若已有基底则仍允许其它配料）
            binder.button.interactable = true;
        }

        // 确认是否可点：保证至少杯子已选与基底/配料或可根据你的需求更严格判断
        confirmButton.interactable = (cupSelected && (currentBase != BaseType.None || currentToppings.Count > 0 || currentSugar != SugarLevel.None || currentIce != IceLevel.Unset));
    }

    private void SetAllInteractable(bool enabled)
    {
        foreach (var b in AllBinders())
            if (b.button) b.button.interactable = enabled;
    }

    private void SetInteractable(Ingredient ing, bool enabled)
    {
        var binder = FindBinder(ing);
        if (binder?.button != null)
            binder.button.interactable = enabled;
    }

    private IEnumerable<IngredientButtonBinder> AllBinders()
    {
        foreach (var b in frontButtons) yield return b;
        foreach (var b in backButtons) yield return b;
    }

    private IngredientButtonBinder FindBinder(Ingredient ing)
    {
        return AllBinders().FirstOrDefault(x => x.ingredient == ing);
    }

    private string EvaluateOrder()
    {
        if (!cupSelected)
            return "当前配方不完整，请先选择杯子。";

        if (currentOrder == null)
            return "当前没有有效订单！";

        // 检查杯型
        if (currentOrder.cupSize != selectedCup)
            return $"配方错误：杯型应为【{ToCN(currentOrder.cupSize)}】";

        if (currentBase != BaseType.None && currentBase != currentOrder.baseType)
            return $"配方错误：基底应为【{ToCN(currentOrder.baseType)}】";

        // 检查糖度
        if (currentOrder.sugarLevel != currentSugar)
            return $"配方错误：糖度应为【{ToCN(currentOrder.sugarLevel)}】";

        // 检查冰量（如果订单指定）
        if (currentOrder.iceLevel != IceLevel.Unset && currentOrder.iceLevel != currentIce)
            return $"配方错误：冰量应为【{ToCN(currentOrder.iceLevel)}】";

        var need = new HashSet<Ingredient>(currentOrder.toppings ?? new List<Ingredient>());
        var have = new HashSet<Ingredient>(currentToppings);

        var missing = need.Except(have).ToList();
        var extra = have.Except(need).ToList();

        if (missing.Count == 0 && extra.Count == 0 &&
            (currentBase == BaseType.None || currentBase == currentOrder.baseType))
            return "✔ 完全匹配！制作成功～";

        string msg = "";
        if (missing.Count > 0) msg += $"缺少：{string.Join("、", missing.Select(ToCN))}。";
        if (extra.Count > 0) msg += $"多加：{string.Join("、", extra.Select(ToCN))}。";
        return msg;
    }

    private void ResetCurrentDrink()
    {
        cupSelected = false;
        selectedCup = CupSize.Medium;
        currentBase = BaseType.None;
        currentToppings.Clear();
        currentSugar = SugarLevel.None;
        currentIce = IceLevel.Unset;
        if (resultText != null) resultText.text = "";
        UpdateCurrentText();
        confirmButton.interactable = false;
    }

    private void UpdateCurrentText()
    {
        var list = new List<string>();
        list.Add(cupSelected ? ToCN(selectedCup) : "（未选杯型）");
        list.Add(currentBase == BaseType.None ? "（未选基底）" : ToCN(currentBase));
        if (currentToppings.Count == 0) list.Add("（未加配料）");
        else list.Add(string.Join("、", currentToppings.Select(ToCN)));
        list.Add($"糖度：{ToCN(currentSugar)}");
        list.Add($"冰量：{(currentIce == IceLevel.Unset ? "（未设）" : ToCN(currentIce))}");
        if (currentText != null) currentText.text = "当前： " + string.Join(" + ", list);
    }

    private void ShowTip(string msg)
    {
        if (resultText != null) resultText.text = msg;
    }

    private void PlaySfx(IngredientButtonBinder binder)
    {
        if (binder?.sfx != null) MiniGameAudio.Instance?.PlaySFX(binder.sfx);
    }

    private void Update()
    {
        if (!isGameActive) return;

        timeRemaining -= Time.deltaTime;
        UpdateCountdownText();

        if (timeRemaining <= 10f && !isHeartbeatPlaying)
        {
            isHeartbeatPlaying = true;
            if (MiniGameAudio.Instance.tenSecondClip != null)
                MiniGameAudio.Instance.PlaytenScecondWarning();
        }

        if (timeRemaining <= 0)
        {
            timeRemaining = 0;
            if (resultText != null) resultText.text = "⌛ 时间到！制作失败～";
            MiniGameAudio.Instance?.PlayError();
            EndGame();
        }
    }

    private void UpdateCountdownText()
    {
        if (countdownText != null)
        {
            int seconds = Mathf.Max(0, Mathf.CeilToInt(timeRemaining));
            countdownText.text = $"剩余时间：{seconds / 60:00}:{seconds % 60:00}";
        }
    }

    private void EndGame()
    {
        isGameActive = false;
        if (GameManager.Instance != null)
        {
            if (EvaluateOrder() == "✔ 完全匹配！制作成功～")
            {
                GameManager.Instance.pendingData.savedStoryFileName = GameManager.Instance.WinStoryFileName;
            }
            else if (IsOnlySugarDifferent(currentOrder))
            {
                // 如果与订单相比只有糖度不同，走 secret 支线
                GameManager.Instance.pendingData.savedStoryFileName = GameManager.Instance.SecretStoryFileName;
            }
            else
            {
                GameManager.Instance.pendingData.savedStoryFileName = GameManager.Instance.LoseStoryFileName;
            }
        }
        SceneManager.LoadScene(Constants.GAME_SCENE);
    }

    /// <summary>
    /// 判断当前制作是否与订单相比 *只有* 糖度不同时。
    /// 要求：杯型、基底、冰量（若订单指定）、以及所有配料集合完全相等，而糖度不等。
    /// </summary>
    private bool IsOnlySugarDifferent(Order order)
    {
        if (order == null) return false;

        // 杯型必须相等
        if (order.cupSize != selectedCup) return false;

        // 基底必须相等
        if (order.baseType != currentBase) return false;

        // 冰量必须相等（如果订单没设为 Unset 且当前也必须匹配；若订单为 Unset 则当前也必须为 Unset 才算相等）
        if (order.iceLevel != currentIce) return false;

        // 配料集合必须相等（顺序不影响）
        var need = new HashSet<Ingredient>(order.toppings ?? new List<Ingredient>());
        var have = new HashSet<Ingredient>(currentToppings);
        if (!need.SetEquals(have)) return false;

        // 最后：糖度必须有问题
        return order.sugarLevel != currentSugar;
       
    }

    private void TogglePanels()
    {
        if (frontPanel == null || backPanel == null) return;

        bool isFrontPanelActive = !frontPanel.activeSelf;
        frontPanel.SetActive(isFrontPanelActive);
        backPanel.SetActive(!isFrontPanelActive);

        foreach (var binder in isFrontPanelActive ? backButtons : frontButtons)
        {
            if (binder.button != null) binder.button.interactable = false;
        }
        foreach (var binder in isFrontPanelActive ? frontButtons : backButtons)
        {
            if (binder.button != null) binder.button.interactable = true;
        }
    }

    private static bool IsBase(Ingredient ing)
    {
        return ing == Ingredient.Milk || ing == Ingredient.OolongTea || ing == Ingredient.Soda;
    }

    private static bool IsCupIngredient(Ingredient ing)
    {
        return ing == Ingredient.Cup_UShape || ing == Ingredient.Cup_Medium || ing == Ingredient.Cup_Large;
    }

    private static CupSize ToCupSize(Ingredient ing)
    {
        switch (ing)
        {
            case Ingredient.Cup_UShape: return CupSize.UShape;
            case Ingredient.Cup_Medium: return CupSize.Medium;
            case Ingredient.Cup_Large: return CupSize.Large;
            default: return CupSize.Medium;
        }
    }

    private static BaseType ToBase(Ingredient ing)
    {
        switch (ing)
        {
            case Ingredient.Milk: return BaseType.Milk;
            case Ingredient.OolongTea: return BaseType.OolongTea;
            case Ingredient.Soda: return BaseType.Soda;
            default: return BaseType.None;
        }
    }

    private static string ToCN(Ingredient ing)
    {
        switch (ing)
        {
            case Ingredient.Cup_UShape: return "U形杯（空杯）";
            case Ingredient.Cup_Medium: return "中杯（空杯）";
            case Ingredient.Cup_Large: return "大杯（空杯）";
            case Ingredient.Milk: return "奶";
            case Ingredient.OolongTea: return "乌龙茶";
            case Ingredient.Soda: return "苏打";
            case Ingredient.Cocoa: return "可可";
            case Ingredient.Jelly: return "果冻";
            case Ingredient.Pearl: return "珍珠";
            case Ingredient.Syrup: return "特调糖浆";
            case Ingredient.Strawberry: return "草莓";
            case Ingredient.Mango: return "芒果";
            case Ingredient.Taro: return "芋泥";
            case Ingredient.IceSlush: return "冰沙";
            case Ingredient.Peach: return "蜜桃";
            case Ingredient.Ice: return "冰块";
            default: return ing.ToString();
        }
    }

    private static string ToCN(CupSize c)
    {
        switch (c)
        {
            case CupSize.UShape: return "U形杯";
            case CupSize.Medium: return "中杯";
            case CupSize.Large: return "大杯";
            default: return "中杯";
        }
    }

    private static string ToCN(SugarLevel s)
    {
        switch (s)
        {
            case SugarLevel.None: return "不含糖";
            case SugarLevel.Half: return "半糖";
            case SugarLevel.Full: return "全糖";
            default: return "不含糖";
        }
    }

    private static string ToCN(IceLevel i)
    {
        switch (i)
        {
            case IceLevel.Less: return "少冰";
            case IceLevel.Normal: return "正常冰";
            default: return "（未设）";
        }
    }

    private static string ToCN(BaseType b)
    {
        switch (b)
        {
            case BaseType.Milk: return "奶";
            case BaseType.OolongTea: return "乌龙茶";
            case BaseType.Soda: return "苏打";
            default: return "（未选基底）";
        }
    }
}
