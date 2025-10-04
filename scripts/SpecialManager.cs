using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using System;
using System.Collections;
using System.IO;
using TMPro;
using UnityEngine.SceneManagement;

public class SpeMiniGameManager : MonoBehaviour
{
    public enum SpeIngredient
    {
        Cup, Milk, OolongTea, Soda,
        Cocoa, Jelly, Pearl, Syrup
    }

    [Serializable]
    public class SpeOrder
    {
        public List<SpeIngredient> SpeIngredients;
    }

    [Header("UI")]
    public TMP_Text SpeTimerText;
    public TMP_Text SpeOrderText;
    public Button SpeUndoButton;
    public Button SpeResetButton;

    [Header("Game Settings")]
    public float SpeGameTime = 60f;
    public List<Button> SpeIngredientButtons;
    public List<SpeOrder> SpeOrderPool;

    private float SpeCurrentTime;
    private List<SpeIngredient> SpeCurrentOrder;
    private List<SpeIngredient> SpePlayerSelection;
    private bool SpeIsPlaying;

    void Start()
    {
        SpeCurrentTime = SpeGameTime;
        SpeIsPlaying = true;

        SpeUndoButton.onClick.AddListener(SpeUndoLastIngredient);
        SpeResetButton.onClick.AddListener(SpeResetSelection);

        SpeGenerateNewOrder();
        StartCoroutine(SpeCountdownTimer());
    }

    private IEnumerator SpeCountdownTimer()
    {
        while (SpeIsPlaying && SpeCurrentTime > 0)
        {
            SpeCurrentTime -= Time.deltaTime;
            SpeTimerText.text = Mathf.Ceil(SpeCurrentTime).ToString();
            yield return null;
        }
        SpeIsPlaying = false;
        SpeEndGame();
    }

    private void SpeGenerateNewOrder()
    {
        // 从订单池随机选一个，并确保包含特调糖浆
        SpeOrder randomOrder = SpeOrderPool[UnityEngine.Random.Range(0, SpeOrderPool.Count)];
        SpeCurrentOrder = new List<SpeIngredient>(randomOrder.SpeIngredients);

        if (!SpeCurrentOrder.Contains(SpeIngredient.Syrup))
            SpeCurrentOrder.Add(SpeIngredient.Syrup);

        SpeOrderText.text = "订单: " + string.Join(" + ", SpeCurrentOrder);
        SpePlayerSelection = new List<SpeIngredient>();
    }

    public void SpeSelectIngredient(int index)
    {
        if (!SpeIsPlaying) return;
        SpeIngredient selected = (SpeIngredient)index;
        SpePlayerSelection.Add(selected);
        SpeCheckOrderCompletion();
    }

    private void SpeCheckOrderCompletion()
    {
        if (SpePlayerSelection.Count == SpeCurrentOrder.Count)
        {
            if (SpePlayerSelection.SequenceEqual(SpeCurrentOrder))
            {
                Debug.Log("订单完成！");
                SpeGenerateNewOrder();
            }
            else
            {
                Debug.Log("配方错误！");
                SpeResetSelection();
            }
        }
    }

    private void SpeUndoLastIngredient()
    {
        if (SpePlayerSelection.Count > 0)
            SpePlayerSelection.RemoveAt(SpePlayerSelection.Count - 1);
    }

    private void SpeResetSelection()
    {
        SpePlayerSelection.Clear();
    }

    private void SpeEndGame()
    {
        Debug.Log("游戏结束！");
    }
}
