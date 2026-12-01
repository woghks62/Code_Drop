using UnityEngine;

public class MinimapCamera : MonoBehaviour
{
    [SerializeField] private Transform _player;
    [SerializeField] private Vector3 _offset = new Vector3(0, 20, 0);

    private void LateUpdate()
    {
        transform.position = _player.position + _offset;
    }
}