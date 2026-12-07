using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float _moveSpeed = 5.0f;
    public float MoveSpeed => _moveSpeed;

    [Header("Squeezing")]
    [SerializeField] private float _squeezeScaleX = 0.5f;
    [SerializeField] private float _maxStamina = 100f;
    [SerializeField] private float _staminaDrainRate = 90f;
    [SerializeField] private float _staminaRecoverRate = 20f;
    private float _currentStamina;
    private float _normalScaleX;

    private bool _isSqueezing = false;
    private bool _wantsToSqueeze = false;
    public bool isAlive = false;

    [Header("Components")]
    [SerializeField] private Slider _staminaSlider;
    [SerializeField] private Image _staminaImage;
    [SerializeField] private Image _staminaImageBackground;
    [SerializeField] private Gradient _staminaGradient;
    [SerializeField] private TextMeshProUGUI _staminaText;
    [SerializeField] private ParticleSystem _squeezePoof;
    [SerializeField] private AudioClip _squeezeSound; 
    [SerializeField] private float _squashScaleY = 0.3f;

    private AudioSource _audioSource;
    private Rigidbody2D _rigidBody;
    private Animator _anim;
    private float _moveInput;

    void Start()
    {
        _rigidBody = GetComponent<Rigidbody2D>();
        _anim = GetComponent<Animator>();
        _audioSource = GetComponent<AudioSource>();
        _normalScaleX = transform.localScale.x;

        _currentStamina = _maxStamina;
        _staminaSlider.maxValue = _maxStamina;
        _staminaSlider.value = _maxStamina;
    }

    void Update()
    {
        if (!isAlive) return;

        _moveInput = Input.GetAxisRaw("Horizontal");
        _wantsToSqueeze = Input.GetKey(KeyCode.Space);
        
        _anim.SetBool("isMoving", _moveInput != 0);

        float staminaPercentage = _currentStamina / _maxStamina;
        _staminaImage.color = _staminaGradient.Evaluate(staminaPercentage);
        _staminaImageBackground.color = _staminaImage.color;
        _staminaText.color = _staminaImage.color;
    }
    
    void FixedUpdate()
    {
        if (!isAlive) return;

        float horizontalMove = _moveInput * _moveSpeed;

        if (transform.position.x < -4f && _moveInput < 0)
        {
            horizontalMove = 0;
        }
        else if (transform.position.x > 4f && _moveInput > 0)
        {
            horizontalMove = 0;
        }

        _rigidBody.velocity = new Vector2(horizontalMove, _rigidBody.velocity.y);

        if (_wantsToSqueeze)
        {
            if (_currentStamina > 0)
            {
                if (!_isSqueezing)
                {
                    _squeezePoof.Play();
                    _audioSource.PlayOneShot(_squeezeSound);
                }
                _isSqueezing = true;
                _currentStamina -= _staminaDrainRate * Time.fixedDeltaTime;
                if (_currentStamina <= 0)
                {
                    _currentStamina = 0;
                    _staminaText.text = "EXHAUSTED";
                }
                _staminaSlider.value = _currentStamina;
            }
            else
            {
                _isSqueezing = false;
            }
        }
        
        else
        {
            _isSqueezing = false;
            _currentStamina += _staminaRecoverRate * Time.fixedDeltaTime;
            _staminaText.text = "STAMINA";
            if (_currentStamina >= _maxStamina)
            {
                _currentStamina = _maxStamina;
            }
            _staminaSlider.value = _currentStamina;
        }

        if (_isSqueezing)
        {
            transform.localScale = new Vector2(_squeezeScaleX, transform.localScale.y);
        }
        else
        {
            transform.localScale = new Vector2(_normalScaleX, transform.localScale.y);
        }
    }
    public void GetSquashed()
    {
        if (!isAlive) return;

        isAlive = false;
        transform.localScale = new Vector2(_normalScaleX, _squashScaleY);
        _moveInput = 0;
        _anim.SetBool("isMoving", false);
        _rigidBody.velocity = Vector2.zero;
        GameManager.Instance.GameOver();
    }
}
