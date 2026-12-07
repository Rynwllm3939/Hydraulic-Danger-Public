using UnityEngine;

public enum PressState
{
    Stopped,
    Rising,
    Falling,
    Landed
}
[RequireComponent(typeof(Rigidbody2D))]
public class PressController : MonoBehaviour
{
    [Header("Components")]
    public Rigidbody2D rigidBody;
    private Vector2 _startPosition;
    public float currentFallSpeed = 5f;
    private float _nextScaleX;
    private bool _hasAppliedScale = false;
    [SerializeField] private float _scaleChangeHeight = 6.5f;
    private PressState _currentPressState = PressState.Stopped;
    public PressState currentPressState => _currentPressState;


    void Awake()
    {
        rigidBody = GetComponent<Rigidbody2D>();
        _startPosition = transform.position;
    }

    void FixedUpdate()
    {
        if (_currentPressState != PressState.Rising) return;

        if (!_hasAppliedScale && rigidBody.position.y >= _scaleChangeHeight)
        {
            transform.localScale = new Vector2(_nextScaleX, transform.localScale.y);
            _hasAppliedScale = true;
        }
        if (rigidBody.position.y >= _startPosition.y)
        {
            rigidBody.velocity = Vector2.zero;
            rigidBody.position = _startPosition;
            StartFalling(currentFallSpeed);    
        }
    }

    private void StartFalling(float fallSpeed)
    {
        _currentPressState = PressState.Falling;
        rigidBody.velocity = new Vector2(0, -fallSpeed);
    }

    public void SetFallSpeed(float fallSpeed)
    {
        currentFallSpeed = fallSpeed;
    }

    public void BeginRise(float newXScale)
    {
        _currentPressState = PressState.Rising;
        _nextScaleX = newXScale;
        _hasAppliedScale = false;
        
        rigidBody.velocity = new Vector2(0, 10f);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.tag == "Player")
        {
            PlayerController player = other.GetComponent<PlayerController>();
            if (currentPressState != PressState.Falling) return;
            player?.GetSquashed();
        }
    }

    public bool TryLand()
    {
        if (_currentPressState != PressState.Falling) return false;
        
        _currentPressState = PressState.Landed;
        rigidBody.velocity = Vector2.zero;
        return true;
    }

    public void StopPress()
    {
        _currentPressState = PressState.Stopped;
        rigidBody.velocity = Vector2.zero;
    }
}
