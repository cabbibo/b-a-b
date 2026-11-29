using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using MagicCurve;
using IMMATERIA;


[ExecuteAlways]
public class SetGatesOnCurve : MonoBehaviour
{


    public Curve curve;

    public GameObject gatePrefab;

    public int numGates;

    public Transform ringParent;

    public float widthMultiplier;

    public Cycle cycle;

    [Tooltip("Keep the gates on the curve : they follow whenever the curve re-bakes (points moved, transform moved). If the gate count doesn't match Num Gates they are rebuilt.")]
    public bool regenerate;


    /*
     * This used to delete every child with
     *
     *     while ( ringParent.childCount > 0 ) DestroyImmediate( ringParent.GetChild( 0 ) );
     *
     * Inside a prefab instance Unity refuses to destroy children that came from the prefab
     * (it logs an error and leaves them), so childCount never dropped and the editor froze.
     * That ran on every OnEnable, which is every instance in the scene each time the prefab
     * is saved, e.g. after moving one of its curve points.
     *
     * Now : if the right number of gates is already there they are only moved back onto the
     * curve. Rebuilding only happens when the count is wrong, it walks the children once
     * (no while loop), and it won't try at all inside a prefab instance, where it can't.
     */
    void OnEnable()
    {
        if (curve == null) curve = GetComponent<Curve>();
        if (curve == null) return;

        curve.BakeChanged.RemoveListener(OnBake);
        curve.BakeChanged.AddListener(OnBake);

        if (curve.bakedPoints != null && curve.bakedPoints.Length > 0) OnBake(curve);
    }

    void OnDisable()
    {
        if (curve != null) curve.BakeChanged.RemoveListener(OnBake);
    }


    void OnBake(Curve c)
    {
        if (!regenerate || ringParent == null || numGates <= 0) return;

        if (ringParent.childCount != numGates)
        {
            if (!Rebuild()) return;
        }

        Place();
    }


    void Place()
    {
        int n = Mathf.Min(numGates, ringParent.childCount);

        for (int i = 0; i < n; i++)
        {
            float v = (float)i / (float)numGates;
            curve.SetTransformFromValueAlongCurve(v, ringParent.GetChild(i), widthMultiplier);
        }
    }


    bool Rebuild()
    {
        if (gatePrefab == null) return false;

#if UNITY_EDITOR
        if (UnityEditor.PrefabUtility.IsPartOfPrefabInstance(ringParent))
        {
            Debug.LogWarning(name + " : can't rebuild gates inside a prefab instance (Unity won't delete the prefab's children). Open the prefab and change it there, or unpack this instance.", this);
            return false;
        }
#endif

        // walk once, backwards, no while : can never spin even if a destroy is refused
        for (int i = ringParent.childCount - 1; i >= 0; i--)
        {
            Transform child = ringParent.GetChild(i);

            if (Application.isPlaying)
            {
                child.SetParent(null); // Destroy waits till end of frame, get it out of the count now
                Destroy(child.gameObject);
            }
            else DestroyImmediate(child.gameObject);
        }

        for (int i = 0; i < numGates; i++)
        {
            GameObject gate = Instantiate(gatePrefab, ringParent);
            gate.SetActive(true);
            // cycle.JumpStart(gate.GetComponent<Cycle>());
        }

        return true;
    }
}
