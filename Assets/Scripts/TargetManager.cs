using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WrenUtils;

public class TargetManager : MonoBehaviour
{

    public GameObject targetPrefab;
    public int targetPoolCount = 5;

    public List<Target> targetPool;
    public int currentTargetIndex = 0;

    public Target currentTarget;



    public Target closestTarget;
    public Target oClosestTarget;
    public float closestDistance = 1000;
    public float oClosestDistance = 1000;




    public void OnEnable()
    {

        targetPool = new List<Target>();
        for (int i = 0; i < targetPoolCount; i++)
        {
            GameObject target = Instantiate(targetPrefab, Vector3.zero, Quaternion.identity);
            target.SetActive(false);
            targetPool.Add(target.GetComponent<Target>());
            target.transform.parent = transform;
        }


    }

    public void OnDisable()
    {
        for (int i = 0; i < targetPoolCount; i++)
        {
            if (targetPool[i] != null)
            {
                Destroy(targetPool[i].gameObject);
            }
        }
    }


    public void SetTarget(Vector3 position)
    {


        print("SETTT");

        currentTargetIndex++;
        if (currentTargetIndex >= targetPoolCount)
        {
            currentTargetIndex = 0;
        }


        targetPool[currentTargetIndex].transform.position = position;
        targetPool[currentTargetIndex].gameObject.SetActive(true);
        targetPool[currentTargetIndex].facingType = 0;
        targetPool[currentTargetIndex].transform.rotation = Quaternion.identity;
        targetPool[currentTargetIndex].OnSet();

        currentTarget = targetPool[currentTargetIndex];


        OnTargetPlace();
    }

    public void SetTarget(Vector3 position, int faceDirection = 0)
    {


        currentTargetIndex++;
        if (currentTargetIndex >= targetPoolCount)
        {
            currentTargetIndex = 0;
        }


        targetPool[currentTargetIndex].transform.position = position;
        targetPool[currentTargetIndex].gameObject.SetActive(true);
        targetPool[currentTargetIndex].facingType = faceDirection;
        targetPool[currentTargetIndex].transform.rotation = Quaternion.identity;
        targetPool[currentTargetIndex].OnSet();

        currentTarget = targetPool[currentTargetIndex];


        OnTargetPlace();

    }

    public void Update()
    {
        if (God.wren != null)
        {

            oClosestDistance = closestDistance;
            oClosestTarget = closestTarget;

            // Erased (hit) targets stay active while they shrink away, so drop them here,
            // otherwise flying through a just-hit target re-adds its pointer after it was cleared
            if (closestTarget != null && !closestTarget.active)
            {
                closestTarget = null;
                closestDistance = 1000;
            }

            for (int i = 0; i < targetPoolCount; i++)
            {
                if (targetPool[i].gameObject.activeSelf && targetPool[i].active)
                {
                    float distance = Vector3.Distance(God.wren.transform.position, targetPool[i].transform.position);
                    if (distance < closestDistance)
                    {
                        closestDistance = distance;
                        closestTarget = targetPool[i];
                    }
                }
            }

        }

        if (oClosestTarget != closestTarget)
        {
            OnTargetChange();
        }

    }


    public void OnTargetChange()
    {

        print("hmmm");

        if (oClosestTarget != null)
        {
            God.wren.interfaceUtils.RemovePointer(oClosestTarget.gameObject.transform);
        }

        if (closestTarget != null)
        {
            God.wren.interfaceUtils.AddPointer(closestTarget.gameObject.transform, 0, new Vector4(0, 0, 0, 1));
        }
    }



    public void DestroyAllPointers()
    {
        for (int i = 0; i < targetPoolCount; i++)
        {
            God.wren.interfaceUtils.RemovePointer(targetPool[i].gameObject.transform);
        }

    }

    public void AddCurrentPointer()
    {
        if (currentTarget != null)
        {
            God.wren.interfaceUtils.AddPointer(currentTarget.gameObject.transform, 0, new Vector4(0, 0, 0, 1));
        }
    }

    public void AddOnlyCurrentPointer(Vector3 position)
    {
        DestroyAllPointers();
        SetTarget(position);


        if (currentTarget != null)
        {
            God.wren.interfaceUtils.AddPointer(currentTarget.gameObject.transform, 0, new Vector4(0, 0, 0, 1));
        }
    }

    public void AddOnlyCurrentPointer(Vector3 position, int faceDirection)
    {
        DestroyAllPointers();
        SetTarget(position, faceDirection);

        if (currentTarget != null)
        {
            God.wren.interfaceUtils.AddPointer(currentTarget.gameObject.transform, 0, new Vector4(0, 0, 0, 1));
        }
    }


    public void AddSingleTarget()
    {

    }

    public void OnTargetPlace()
    {

    }

    public void HitTarget(float speed)
    {
        print("hit");
        if (currentTarget != null)
        {
            currentTarget.OnHit(speed);
        }
    }

    public void EraseCurrentTarget()
    {

        print("erase");
        if (currentTarget != null)
        {
            currentTarget.Erase();
        }
    }

    public void EraseAllTargets()
    {
        for (int i = 0; i < targetPoolCount; i++)
        {
            God.wren.interfaceUtils.RemovePointer(targetPool[i].gameObject.transform);
            targetPool[i].Erase();
        }


    }




}
