using System.Collections;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class ControllPlayer : MonoBehaviour
{
    public Transform[] joints;
    public Vector3[] copy_joints;
    public bool asdas = false;
    public float minMove = 0.5f;
    public float horizontalSlack = 2.0f;
    private float MaxMinY;
    private int lastDir = 0;
    private int updowncount = 0;
    private DistanceJoint2D mainString;
    private float baseAnchorX;
    void Start()
    {
        copy_joints = new Vector3[joints.Length];
        foreach (var joint in joints)
        {
            copy_joints[joint.GetSiblingIndex()] = joint.GetComponent<TargetJoint2D>().target;
            if (mainString == null)
            {
                var dj = joint.GetComponent<DistanceJoint2D>();
                if (dj != null)
                {
                    mainString = dj;
                    mainString.autoConfigureConnectedAnchor = false;
                    baseAnchorX = mainString.connectedAnchor.x;
                }
            }
        }
    }
    public void JointsAngular()
    {
        foreach (var joint in joints)
        {
            joint.GetComponent<Rigidbody2D>().angularDamping = 14;
            joint.GetComponent<Rigidbody2D>().gravityScale = 15;
        }
    }
    public void ResetJointsAngular()
    {
        foreach (var joint in joints)
        {
            joint.GetComponent<Rigidbody2D>().angularDamping = 4;
            joint.GetComponent<Rigidbody2D>().gravityScale = 5;
        }
    }
    public void ResetUpDown()
    {
        IsUpAndDown = false;
        lastDir = 0;
        updowncount = 0;
    }
    void UpDownCheckStart(float startY)
    {
        MaxMinY = startY;
        lastDir = 0;
        updowncount = 0;
    }
    bool Check(float Y)
    {
        if (lastDir <= 0)
        {
            if (Y < MaxMinY) MaxMinY = Y;
            if (Y - MaxMinY >= minMove)
            {
                if (asdas)
                {
                    if (lastDir == -1) updowncount++;
                    lastDir = 1;
                    MaxMinY = Y;
                }
            }
        }
        if (lastDir >= 0)
        {
            if (Y > MaxMinY) MaxMinY = Y;
            if (MaxMinY - Y >= minMove)
            {
                if (lastDir == 1) updowncount++;
                lastDir = -1;
                MaxMinY = Y;
            }
        }
        return updowncount > 2;
    }

    void Update()
    {
        HandlePlayer();
        UpdateStringSlack();
    }
    public void ResetAnchor()
    {
        if (mainString == null) return;
        mainString.connectedAnchor = new Vector2(baseAnchorX, mainString.connectedAnchor.y);
    }
    private void UpdateStringSlack()
    {
        if (mainString == null || mainString.connectedBody == null) return;
        if (!CanHandle) return;
        Transform bar = mainString.connectedBody.transform;
        float targetX = baseAnchorX;
        if (activeJoint != null)
        {
            float localX = bar.InverseTransformPoint(mainString.transform.position).x;
            targetX = Mathf.Clamp(localX, baseAnchorX - horizontalSlack, baseAnchorX + horizontalSlack);
        }
        float curX = Mathf.Lerp(mainString.connectedAnchor.x, targetX, Time.deltaTime * 10f);
        mainString.connectedAnchor = new Vector2(curX, mainString.connectedAnchor.y);
    }
    public float grabstartX = 0;
    public TargetJoint2D activeJoint;
    public bool CanHandle = false;
    public bool IsUpAndDown = false;
    private void HandlePlayer()
    {
        if (!CanHandle)
        {
            if (activeJoint != null)
            {
                activeJoint.enabled = false;
                activeJoint = null;
            }
            return;
        }
        var m = Mouse.current;
        Vector2 mousePos = Camera.main.ScreenToWorldPoint(m.position.ReadValue());
        if (m.leftButton.wasPressedThisFrame)
        {
            Collider2D c = Physics2D.OverlapPoint(mousePos);
            if (c != null && c.gameObject.CompareTag("Player"))
            {
                if (asdas)
                {
                    if (c.gameObject.name == "head" || c.gameObject.name == "body")
                    {
                        TargetJoint2D joint = c.gameObject.GetComponent<TargetJoint2D>();
                        activeJoint = joint;
                        joint.enabled = true;
                        UpDownCheckStart(activeJoint.transform.position.y);
                        grabstartX = mousePos.x;
                        joint.anchor = c.transform.InverseTransformPoint(mousePos);
                    }
                }
                else
                {
                    TargetJoint2D joint = c.gameObject.GetComponent<TargetJoint2D>();
                    activeJoint = joint;
                    joint.enabled = true;
                    joint.anchor = c.transform.InverseTransformPoint(Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue()));
                }
            }
        }
        if (activeJoint != null)
        {
            if (Check(activeJoint.transform.position.y) && asdas)
            {
                IsUpAndDown = true;
                
            }
            activeJoint.target = asdas ? new Vector2(grabstartX, mousePos.y) : mousePos;
        }
        if (m.leftButton.wasReleasedThisFrame && activeJoint != null)
        {
            activeJoint.enabled = false;
            activeJoint = null;
        }
    }
}
