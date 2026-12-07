using UnityEngine;

public class GroundTrigger : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        if(other.gameObject.tag == "Press")
        {
            if(other.TryGetComponent<PressController>(out PressController press))
            {
                GameManager.Instance.PressHasLanded(press);
            }
        }
    }
}
