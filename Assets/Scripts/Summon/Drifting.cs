using UnityEngine;

// Something that floats: it turns slowly and rises and sinks a little.
public class Drifting : MonoBehaviour {
    float turn, height, phase;
    Vector3 home;

    public void Set(float turn, float height, float phase) {
        this.turn = turn;
        this.height = height;
        this.phase = phase;
        home = transform.localPosition;
    }

    void Update() {
        transform.localPosition = home + Vector3.up * (Mathf.Sin(Time.time * .5f + phase) * height);
        transform.Rotate(0, turn * Time.deltaTime, turn * .4f * Time.deltaTime, Space.World);
    }
}
