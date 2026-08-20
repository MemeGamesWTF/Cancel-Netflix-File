using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UI;
using static UnityEngine.GraphicsBuffer;
using static UnityEngine.ParticleSystem;
public class BasePlayer : MonoBehaviour
{
    public float moveSpeed = 10f;

    [Tooltip("X limits for player movement")]
    public float xMin = -2f;
    public float xMax = 2f;
    private float targetX;
    private Camera mainCamera;
    public UnityEngine.UI.Slider friendEnemySlider;
    public float sliderStep = 0.05f;
    private Rigidbody2D rb;
    public float sliderDecayRate = 0.05f;

    public ParticleSystem particle;
    public ParticleSystem poof;

    public GameObject slimePrefabHammer;
    public bool showOnlyOnPress = false;
    void Start()
    {
        mainCamera = Camera.main;
        targetX = transform.position.x;

       // rb = GetComponent<Rigidbody2D>();
        // Freeze rotation so physics doesn't spin the player
       // rb.freezeRotation = true;
    }


    void Update()
    {
        if (!GameManager.Instance.GameState)
            return;

        DetectTapAndDestroy();
        ReduceSliderValue();
        // HandleInput();
        // MovePlayer();
    }

   
    private void DetectTapAndDestroy()
    {
        // For mouse (in editor) or single touch (on device)
        bool tapped = Input.GetMouseButtonDown(0);
        Vector2 tapPosition = Vector2.zero;


        if (tapped)
        {
            tapPosition = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        }

        if (Input.touchCount > 0 && Input.touches[0].phase == TouchPhase.Began)
        {
            tapped = true;
            tapPosition = Camera.main.ScreenToWorldPoint(Input.touches[0].position);
        }


        if (!tapped)
            return;

        // Raycast at the tap point
       // Vector2 tapPosition = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        RaycastHit2D hit = Physics2D.Raycast(tapPosition, Vector2.zero);
        if (hit.collider != null)
        {
            var go = hit.collider.gameObject;
            if (go.CompareTag("Enemy"))
            {

                Vector2 spawnPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                GameManager.Instance.SpawnSlimeAt(spawnPos);
               
                // or GameOver(), etc.
            }
            else if (go.CompareTag("Friend"))
            {
                Destroy(go);
                SpawnSlimeAt(tapPosition);
                GameManager.Instance.Tap.Play();
                GameManager.Instance.friendTapCount++;
                GameManager.Instance.AddScore();

                ChangeSliderValue(sliderStep);

               
                Vector2 spawnPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);

            }
        }
    }

    private void ChangeSliderValue(float delta)
    {
        if (friendEnemySlider == null)
            return; // or log a warning if you want

        float newVal = Mathf.Clamp(friendEnemySlider.value + delta, friendEnemySlider.minValue, friendEnemySlider.maxValue);
        friendEnemySlider.value = newVal;
    }
  
    private void UpdateTargetX(Vector3 screenPosition)
    {
        Vector3 worldPoint = mainCamera.ScreenToWorldPoint(
            new Vector3(screenPosition.x, screenPosition.y,
            Mathf.Abs(mainCamera.transform.position.z - transform.position.z))
        );

        targetX = Mathf.Clamp(worldPoint.x, xMin, xMax);
    }

    private void ReduceSliderValue()
    {
        if (friendEnemySlider == null)
            return;

        // If already at or below min, nothing to do
        if (friendEnemySlider.value <= friendEnemySlider.minValue)
            return;

        float decayed = friendEnemySlider.value - sliderDecayRate * Time.deltaTime;
        friendEnemySlider.value = Mathf.Clamp(decayed, friendEnemySlider.minValue, friendEnemySlider.maxValue);
    }
    public void GameOver()
    {
        GameManager.Instance.GameOVer();
    }

    private void SpawnSlimeAt(Vector2 position)
    {
        particle.transform.position = position;

        // Play the particle system at that position
        particle.Play();

     
        GameObject slime1 = Instantiate(slimePrefabHammer, position, Quaternion.identity);
   
        StartCoroutine(DeactivateAfterDelay(slime1, 0.3f)); 
    }

    private IEnumerator DeactivateAfterDelay(GameObject obj, float delay)
    {
        yield return new WaitForSeconds(delay);
        Destroy(obj); // Use Destroy if instantiating, or obj.SetActive(false) if reusing
    }

    public void Reset()
    {
        friendEnemySlider.value = 0.25f;
        targetX = 0f;
        transform.position = new Vector3(0f, transform.position.y, transform.position.z);
        // any reset logic you need
    }

   

    
}
