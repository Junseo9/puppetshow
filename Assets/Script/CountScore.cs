using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
public class CountScore : MonoBehaviour
{
    public ControllPlayer controllPlayer;
    private TargetJoint2D TargetJoint2D;
    public Image scoreImage;
    Vector2 mousePos;
    public float score = 0;
    public float totalscore = 0;
    public bool goCount = false;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        TargetJoint2D = controllPlayer.activeJoint;
        mousePos = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
    }

    // Update is called once per frame
    void Update()
    {
        CountScores();
        if (goCount)
        {
            totalscore += score/1000;
        }
    }
    private void CountScores()
    {
        if (TargetJoint2D != controllPlayer.activeJoint && controllPlayer.activeJoint != null)
        {
            TargetJoint2D = controllPlayer.activeJoint;
        }
        score = 0;
        float vX, vY;
        vX = TargetJoint2D.attachedRigidbody.linearVelocityX;
        vY = TargetJoint2D.attachedRigidbody.linearVelocityY;
        float temp_score = Mathf.Sqrt(vX * vX + vY * vY);
        Vector2 temp_mousepos = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        float temp_score2 = Mathf.Sqrt((mousePos.x - temp_mousepos.x) * (mousePos.x - temp_mousepos.x) + (mousePos.y - temp_mousepos.y) * (mousePos.y - temp_mousepos.y));
        float temp_score3 = temp_score + temp_score2;
        score = temp_score3;
        Debug.Log("Score : " + score);
    }
}
