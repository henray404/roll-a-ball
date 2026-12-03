using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    public float speed = 10;
    public float timeLimit = 60f;
    public float boostMultiplier = 2f;
    public float boostDuration = 5f;
    public float enemySpeedStep = 0.25f;
    public TextMeshProUGUI countText;
    public TextMeshProUGUI timerText;
    public GameObject winTextObject;
    public NavMeshAgent enemyAgent;

    private Rigidbody rb;
    private int count;
    private float movementX;
    private float movementY;
    private float timeLeft;
    private float boostUntil;
    private bool finished;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        // Bola diam tidak boleh tidur, supaya musuh (collider tanpa Rigidbody) tetap memicu tabrakan.
        rb.sleepThreshold = 0f;
        count = 0;
        timeLeft = timeLimit;
        SetCountText();
        winTextObject.SetActive(false);
    }

    void OnMove(InputValue movementValue)
    {
        Vector2 movementVector = movementValue.Get<Vector2>();
        movementX = movementVector.x;
        movementY = movementVector.y;
    }

    void SetCountText()
    {
        countText.text = "Count: " + count.ToString();
        if (count >= 12)
        {
            finished = true;
            ShowEndText("You Win!");
            Destroy(GameObject.FindGameObjectWithTag("Enemy"));
        }
    }

    // Modifikasi: batas waktu. Habis waktu sebelum 12 pickup = kalah.
    void Update()
    {
        if (finished) return;
        timeLeft -= Time.deltaTime;
        timerText.text = "Time: " + Mathf.CeilToInt(Mathf.Max(timeLeft, 0f)) + (IsBoosted() ? "\nSPEED x2" : "");
        if (timeLeft <= 0f) Lose();
    }

    bool IsBoosted()
    {
        return Time.time < boostUntil;
    }

    void FixedUpdate()
    {
        Vector3 movement = new Vector3(movementX, 0.0f, movementY);
        rb.AddForce(movement * speed * (IsBoosted() ? boostMultiplier : 1f));
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.CompareTag("PickUp"))
        {
            other.gameObject.SetActive(false);
            count = count + 1;
            // Modifikasi: musuh makin cepat tiap pickup diambil.
            if (enemyAgent != null) enemyAgent.speed += enemySpeedStep;
            SetCountText();
        }
        // Modifikasi: power-up kecepatan sementara.
        else if (other.gameObject.CompareTag("PowerUp"))
        {
            other.gameObject.SetActive(false);
            boostUntil = Time.time + boostDuration;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Enemy")) Lose();
    }

    void ShowEndText(string message)
    {
        winTextObject.SetActive(true);
        winTextObject.GetComponent<TextMeshProUGUI>().text = message + "\nPress R to restart";
    }

    void Lose()
    {
        finished = true;
        ShowEndText("You Lose!");
        Destroy(gameObject);
    }
}
