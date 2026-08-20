using UnityEngine;

public class Face : MonoBehaviour
{
    public Vector2 direction = Vector2.up;
    public float speed = 2f;
    public bool useLocalSpace = false; // if true, moves in local space

    private void Update()
    {
        if (useLocalSpace)
            transform.Translate(direction * speed * Time.deltaTime, Space.Self);
        else
            transform.Translate(direction * speed * Time.deltaTime, Space.World);
    }


}
