using UnityEngine;

public class PlayerData : MonoBehaviour
{
    public string playerName;
    public float timeLimit;
    public string orderContent;
    public static PlayerData Instance { get; private set; }
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            orderContent = "Milk+Syrup"; // 默认订单：奶 + 特调糖浆
            timeLimit = 15f; // 默认时间限制：30秒
        }
        else
        {
            Destroy(gameObject);
        }
    }
}