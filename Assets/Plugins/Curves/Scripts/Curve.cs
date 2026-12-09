using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Unity.Mathematics.math;
using Unity.Mathematics;
using UnityEngine.Events;


namespace MagicCurve
{



    [ExecuteInEditMode]
    [RequireComponent(typeof(AudioSource))]
    public class Curve : MonoBehaviour
    {

        public bool closed;
        public bool showCurve = true;
        public bool showAddPositions = true;
        public bool showEvenBasis = true;
        public bool showEvenMovementBasis;
        public bool showCurveMovementBasis;
        public bool showPointArrows;


        public bool showBakedPoints;


        public int evenBasisVizCount = 30;
        public int addPointVizCount = 30;

        public float curveVizSpeed = .1f;


        public bool showAllControls = false;
        public bool showRotateControls = true;
        public bool showScaleControls = true;
        public bool showMoveControls = true;

        public bool haveFun;

        public bool intersectOnPlace;
        public bool intersectOnMove;
        public float intersectOffset;

        public Font labelFont;

        public UnityEvent FullBakeEvent = new UnityEvent();


        [Range(.1f, 2)]
        public float interfaceScale = 1;


        [Range(60, 1000)]
        public int curveVizLength = 200;




        [Range(100, 1000)]
        public int bakingStepResolution = 100;

        [Range(100, 1000)]
        public float bakingPrecision = 100;

        [Range(.1f, 100)]
        public float stepLength = .3f;
        private float oStepLength;

        [Range(.001f, 1)]
        public float stepResolution = .5f;
        private float oStepResolution;

        public int selectedPoint;

        public ComputeBuffer pointBuffer;
        public ComputeBuffer powerBuffer;

        public Matrix4x4[] pointMatrices;

        // WORLD space, derived from the local lists below whenever the transform moves.
        // Everything that reads the curve (and the editor handles) uses these.
        public List<Vector3> positions;
        public List<Quaternion> rotations;
        public List<Vector3> powers;

        /*
         * LOCAL space, relative to this transform : the real shape of the curve. Because the
         * points live here, moving, rotating or scaling the object (or anything above it)
         * carries the whole curve with it, and a prefab dropped somewhere new brings its
         * curve along instead of leaving the points where the prefab was first made.
         */
        [HideInInspector] public List<Vector3> localPositions = new List<Vector3>();
        [HideInInspector] public List<Quaternion> localRotations = new List<Quaternion>();
        [HideInInspector] public List<Vector3> localPowers = new List<Vector3>();
        [SerializeField, HideInInspector] bool localSpace;

        // what 'closed' was when the baked data was made. if they differ the bake is stale
        // (toggling closed in the inspector used to change the shape without re-baking, so
        // everything built from the bake went out of step with the curve)
        [SerializeField, HideInInspector] bool bakedClosed;

        [System.NonSerialized] Matrix4x4 syncedMatrix;
        [System.NonSerialized] bool deriving;


        public Bounds bounds;
        public float totalCurveLength;

        [HideInInspector] public float[] bakedDists;
        [HideInInspector] public Vector3[] bakedPoints;
        [HideInInspector] public Vector3[] bakedTangents;
        [HideInInspector] public Vector3[] bakedDirections;
        [HideInInspector] public Vector3[] bakedNormals;
        [HideInInspector] public Vector2[] bakedIDs;
        [HideInInspector] public float[] bakedWidths;
        [HideInInspector] public Matrix4x4[] bakedMatrices;

        public int bakedDistCount;


        public bool doAudio;
        public float audioVolume;

        public AudioClip moveClip;
        public AudioClip scaleClip;
        public AudioClip rotateClip;
        public AudioClip addNodeClip;
        public AudioClip deleteNodeClip;
        public AudioClip errorClip;
        public AudioClip selectNodeClip;

        private AudioSource audioSource;



        public CurveEvent BakeChanged = new CurveEvent();
        public CurveEvent CurveChanged = new CurveEvent();




        float3 p; float3 d; float3 t; float w; float2 id1;
        float3 p2; float3 d2; float3 t2; float w2; float2 id2;
        float3 u; float3 r;

        // Start is called before the first frame update
        void OnEnable()
        {

            oStepLength = stepLength;
            oStepResolution = stepResolution;
            audioSource = GetComponent<AudioSource>();

            ResetValues();
            MigrateToLocalSpace();

            // put the world points wherever THIS instance is. only re-bake when that actually
            // moved something (a fresh prefab drop, a migration) or there is nothing baked yet,
            // so loading a scene behaves exactly as it used to
            deriving = true;
            bool moved = DeriveWorld(transform.localToWorldMatrix);
            if (moved || bakedPoints == null || bakedPoints.Length == 0 || bakedClosed != closed)
            {
                FullBake();
            }
            deriving = false;

            if (moveClip == null) moveClip = (AudioClip)Resources.Load("tongueClick");
            if (scaleClip == null) scaleClip = (AudioClip)Resources.Load("tongueClick");
            if (rotateClip == null) rotateClip = (AudioClip)Resources.Load("tongueClick");
            if (addNodeClip == null) addNodeClip = (AudioClip)Resources.Load("tongueClick");
            if (deleteNodeClip == null) deleteNodeClip = (AudioClip)Resources.Load("tongueClick");
            if (errorClip == null) errorClip = (AudioClip)Resources.Load("tongueClick");
            if (selectNodeClip == null) selectNodeClip = (AudioClip)Resources.Load("tongueClick");


        }

#if UNITY_EDITOR
        // inspector edits (closed, baking settings) : bake right after, not on the next drag.
        // delayCall because baking rebuilds meshes, which Unity doesn't allow inside OnValidate
        void OnValidate()
        {
            UnityEditor.EditorApplication.delayCall -= BakeAfterValidate;
            UnityEditor.EditorApplication.delayCall += BakeAfterValidate;
        }

        void BakeAfterValidate()
        {
            if (this == null || !isActiveAndEnabled || positions == null || positions.Count < 2) return;
            if (bakedClosed != closed) FullBake();
        }
#endif

        void ResetValues()
        {

            if (positions == null)
            {
                positions = new List<Vector3>();
                rotations = new List<Quaternion>();
                powers = new List<Vector3>();
            }


            if (positions.Count == 0)
            {

                print("addingPoints");
                positions.Add(transform.position);
                rotations.Add(transform.rotation);
                powers.Add(transform.localScale);


                positions.Add(transform.position + transform.forward);
                rotations.Add(transform.rotation);
                powers.Add(transform.localScale);

                if (pointMatrices == null)
                {
                    pointMatrices = new Matrix4x4[2];
                    pointMatrices[0].SetTRS(positions[0], rotations[0], powers[0]);
                    pointMatrices[1].SetTRS(positions[1], rotations[1], powers[1]);

                }

                FullBake();
                //FullBake();

            }


        }


        public void FullBake()
        {
            bakedClosed = closed;
            UpdateMatrices();
            SetBakingParameters();
            ArcLengthParameterization(stepLength, stepResolution);
            oStepLength = stepLength;
            oStepResolution = stepResolution;

            FullBakeEvent.Invoke();
        }


        public void DeletePoint()
        {

            if (positions.Count > 2)
            {

                positions.Remove(positions[selectedPoint]);
                rotations.Remove(rotations[selectedPoint]);
                powers.Remove(powers[selectedPoint]);

                if (selectedPoint == positions.Count)
                {
                    selectedPoint -= 1;
                }

                playClip(deleteNodeClip);

            }
            else
            {

                playClip(errorClip);

            }

        }



        public void SelectNode(int v)
        {
            selectedPoint = v;
            playClip(selectNodeClip);
        }


        public void AddPoint(float v)
        {


            float2 id;
            GetDataFromValueAlongCurve(v, out p, out d, out u, out r, out w, out id);

            //for( int i = 0; i < positions.Count; i++ ){


            // see if this is where we should be creating the positions

            int id1 = (int)id.x;
            int id2 = (id1 + 1) % positions.Count;
            int id3 = id1 + 2 % positions.Count;

            float c = closed ? 0 : 1;
            //float fCount = 


            positions.Insert(id2, p);
            rotations.Insert(id2, Quaternion.LookRotation(d, -cross(d, t)));
            powers.Insert(id2, new Vector3(1, 1, w));

            selectedPoint = id2;

            //TODO calculate powers
            //powers[i].position

            Vector3 p1 = positions[id1];
            Vector3 p2 = positions[id1] + (rotations[id1] * float3(0, 0, 1) * powers[id1].x);
            Vector3 p3 = positions[id3] - (rotations[id3] * float3(0, 0, 1) * powers[id3].y);
            Vector3 p4 = positions[id3];

            Vector3 b1 = (p1 + p2) / 2;
            Vector3 b2 = (p2 + p3) / 2;
            Vector3 b3 = (p3 + p4) / 2;

            Vector3 t1 = (b1 + b2) / 2;
            Vector3 t2 = (b2 + b3) / 2;

            float pow1 = (p1 - b1).magnitude;
            float pow2 = (t1 - positions[id2]).magnitude;
            float pow3 = (t2 - positions[id2]).magnitude;
            float pow4 = (p4 - b3).magnitude;

            ChangePowerX(id1, pow1);
            ChangePowerY(id2, pow2);
            ChangePowerX(id2, pow3);
            ChangePowerY(id3, pow4);

            FullBake();


            //}





            playClip(addNodeClip);

        }



        public void AddPointAtEnd(Ray ray)
        {



            float dist = length(positions[selectedPoint] - ray.origin);

            if (intersectOnPlace)
            {

                RaycastHit hit;
                // Does the ray intersect any objects excluding the player layer
                if (Physics.Raycast(ray, out hit, Mathf.Infinity))
                {
                    dist = hit.distance;
                    print("HIT");
                }

            }
            float3 newPos = ray.origin + ray.direction * dist;
            float3 dir = newPos - (float3)positions[selectedPoint];
            Quaternion q = Quaternion.LookRotation(dir, rotations[selectedPoint] * float3(0, 1, 0));// rotations[ selectedPoint ];
            float3 power = float3(length(dir) * .3f, length(dir) * .3f, powers[selectedPoint].z);


            positions.Insert(selectedPoint + 1, newPos);
            rotations.Insert(selectedPoint + 1, q);
            powers.Insert(selectedPoint + 1, power);

            selectedPoint = selectedPoint + 1;

            playClip(addNodeClip);



        }



        public void playClip(AudioClip clip)
        {

            audioSource.pitch = 1;
            audioSource.clip = clip;
            audioSource.volume = audioVolume;
            audioSource.Play();

        }

        public void playClip(AudioClip clip, float p)
        {

            audioSource.pitch = p;
            audioSource.clip = clip;
            audioSource.volume = audioVolume;
            audioSource.Play();

        }

        public void UpdateMatrices()
        {

            // the world points were just edited (handles, add, delete) : remember the new shape
            // relative to the transform. skipped when the world points were themselves just
            // derived from the local ones, so the two never drift by round tripping
            if (!deriving)
            {
                CaptureLocal(transform.localToWorldMatrix);
            }

            CurveChanged.Invoke(this);
            if (pointMatrices == null || pointMatrices.Length != positions.Count)
            {
                pointMatrices = new Matrix4x4[positions.Count];
            }

            for (int i = 0; i < pointMatrices.Length; i++)
            {
                pointMatrices[i].SetTRS(positions[i], rotations[i], Vector3.one);
            }
        }


        // Update is called once per frame
        void Update()
        {

            if (oStepLength != stepLength || oStepResolution != stepResolution || bakedClosed != closed)
            {
                FullBake();
            }

            if (positions == null || localPositions == null)
            {
                return;
            }

            // points were added or removed without a bake (shouldn't happen, but cheap to catch)
            if (localPositions.Count != positions.Count)
            {
                CaptureLocal(transform.localToWorldMatrix);
            }

            // the transform, or something above it, moved / rotated / scaled : the curve follows
            Matrix4x4 m = transform.localToWorldMatrix;
            if (m != syncedMatrix)
            {
                deriving = true;
                DeriveWorld(m);
                FullBake();
                deriving = false;
            }

            oStepLength = stepLength;
            oStepResolution = stepResolution;
        }


        /*
         * LOCAL <-> WORLD
         *
         * Rotations go through the matrix as a forward and an up vector rather than as a
         * quaternion, so a squashed or stretched parent bends the handles the way it bends
         * everything else. Powers are lengths along the handles (x forward, y back) and across
         * them (z width), so they scale by how much the matrix stretches those directions.
         */
        bool DeriveWorld(Matrix4x4 m)
        {
            syncedMatrix = m;

            if (localPositions == null)
            {
                return false;
            }

            int n = localPositions.Count;
            bool moved = positions.Count != n;

            while (positions.Count < n) positions.Add(Vector3.zero);
            while (rotations.Count < n) rotations.Add(Quaternion.identity);
            while (powers.Count < n) powers.Add(Vector3.one);
            if (positions.Count > n) positions.RemoveRange(n, positions.Count - n);
            if (rotations.Count > n) rotations.RemoveRange(n, rotations.Count - n);
            if (powers.Count > n) powers.RemoveRange(n, powers.Count - n);

            for (int i = 0; i < n; i++)
            {
                Quaternion lr = localRotations[i];
                Vector3 f = m.MultiplyVector(lr * Vector3.forward);
                Vector3 u = m.MultiplyVector(lr * Vector3.up);
                Vector3 s = m.MultiplyVector(lr * Vector3.right);

                Vector3 p = m.MultiplyPoint3x4(localPositions[i]);
                Quaternion r = Look(f, u, rotations[i]);
                Vector3 pw = new Vector3(localPowers[i].x * f.magnitude, localPowers[i].y * f.magnitude, localPowers[i].z * s.magnitude);

                if (!moved && ((positions[i] - p).sqrMagnitude > 1e-8f || Quaternion.Angle(rotations[i], r) > .01f || (powers[i] - pw).sqrMagnitude > 1e-8f))
                {
                    moved = true;
                }

                positions[i] = p;
                rotations[i] = r;
                powers[i] = pw;
            }

            return moved;
        }


        void CaptureLocal(Matrix4x4 m)
        {
            if (positions == null || Mathf.Abs(m.determinant) < 1e-12f)
            {
                return;
            }

            Matrix4x4 inv = m.inverse;
            int n = positions.Count;

            localPositions.Clear();
            localRotations.Clear();
            localPowers.Clear();

            for (int i = 0; i < n; i++)
            {
                Quaternion wr = i < rotations.Count ? rotations[i] : Quaternion.identity;
                Vector3 wp = i < powers.Count ? powers[i] : Vector3.one;

                Quaternion lr = Look(inv.MultiplyVector(wr * Vector3.forward), inv.MultiplyVector(wr * Vector3.up), Quaternion.identity);

                float fs = m.MultiplyVector(lr * Vector3.forward).magnitude;
                float ss = m.MultiplyVector(lr * Vector3.right).magnitude;

                localPositions.Add(inv.MultiplyPoint3x4(positions[i]));
                localRotations.Add(lr);
                localPowers.Add(new Vector3(
                    fs > 1e-6f ? wp.x / fs : wp.x,
                    fs > 1e-6f ? wp.y / fs : wp.y,
                    ss > 1e-6f ? wp.z / ss : wp.z));
            }

            localSpace = true;
            syncedMatrix = m;
        }


        static Quaternion Look(Vector3 forward, Vector3 up, Quaternion fallback)
        {
            if (forward.sqrMagnitude < 1e-12f || up.sqrMagnitude < 1e-12f)
            {
                return fallback;
            }

            return Quaternion.LookRotation(forward, up);
        }


        /*
         * Curves made before local space existed only have world points. Work out what they
         * were relative to. For a scene object that is just its own transform. For a prefab
         * instance whose points were never touched in the scene, the points still say where
         * they were in the PREFAB, so they are taken relative to the prefab's own root,
         * which is what makes a freshly dropped old prefab land with its curve.
         */
        void MigrateToLocalSpace()
        {
            if (positions == null)
            {
                return;
            }

            if (localSpace && localPositions != null && localPositions.Count == positions.Count)
            {
                return;
            }

            if (localPositions == null) localPositions = new List<Vector3>();
            if (localRotations == null) localRotations = new List<Quaternion>();
            if (localPowers == null) localPowers = new List<Vector3>();

            CaptureLocal(AuthoredMatrix());
        }


        Matrix4x4 AuthoredMatrix()
        {
#if UNITY_EDITOR
            Curve source = UnityEditor.PrefabUtility.GetCorrespondingObjectFromSource(this);

            if (source != null && source != this && !source.localSpace)
            {
                bool pointsOverridden = false;
                var mods = UnityEditor.PrefabUtility.GetPropertyModifications(this);

                if (mods != null)
                {
                    foreach (var mod in mods)
                    {
                        if (mod.target == source && mod.propertyPath.StartsWith("positions"))
                        {
                            pointsOverridden = true;
                            break;
                        }
                    }
                }

                if (!pointsOverridden)
                {
                    return source.transform.localToWorldMatrix;
                }
            }
#endif
            return transform.localToWorldMatrix;
        }


        // for mesh builders : one mesh reused across rebuilds instead of a new one per bake
        public static Mesh ReuseMesh(ref Mesh mesh, string name)
        {
            if (mesh == null)
            {
                mesh = new Mesh();
                mesh.name = name;
                mesh.hideFlags = HideFlags.DontSave;
            }
            else
            {
                mesh.Clear();
            }

            return mesh;
        }

        public static void DestroyMesh(ref Mesh mesh)
        {
            if (mesh == null) return;
            if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh);
            mesh = null;
        }




        public float3 GetPositionAlongPath(float v)
        {

            float3 pos; float3 tang; float3 dir; float width;

            GetCubicInformation(v, out pos, out tang, out dir, out width, out float2 id1);
            return pos;

        }


        public void ChangePowerX(int i, float v)
        {
            powers[i] = new Vector3(v, powers[i].y, powers[i].z);
        }
        public void ChangePowerY(int i, float v)
        {
            powers[i] = new Vector3(powers[i].x, v, powers[i].z);
        }
        public void ChangePowerZ(int i, float v)
        {
            powers[i] = new Vector3(powers[i].x, powers[i].y, v);
        }

        public void GetCubicInformation(float val, out float3 position, out float3 direction, out float3 tangent, out float width, out float2 id)
        {


            float3 p0 = 0;
            float3 v0 = 0;
            float3 p1 = 0;
            float3 v1 = 0;

            float3 p2 = float3(0.0f, 0.0f, 0.0f);

            float vPP = positions.Count;

            float c = closed ? 0 : 1;
            float baseVal = val * (vPP - c);

            int baseUp = (int)(floor(baseVal)) % positions.Count;
            int baseDown = (int)(ceil(baseVal)) % positions.Count;

            baseVal %= positions.Count;

            // TOD MAKE UNIFORM
            float3 up = float3(0, 1, 0);


            id = new float2((float)baseUp, (float)baseDown);

            if (baseUp == baseDown || (baseVal % 1) == 0)
            {

                float4x4 pointMatrix = pointMatrices[(int)baseVal];

                float3 pointPower = powers[(int)baseVal];
                position = mul(pointMatrix, float4(0, 0, 0, 1)).xyz;
                direction = normalize(mul(pointMatrix, float4(0, 0, 1, 0)).xyz);


                tangent = normalize(mul(pointMatrix, float4(0, 1, 0, 0)).xyz);
                tangent = normalize(cross(direction, tangent));

                width = pointPower.z;//lerp( pointPower.z , pointDownPower.z , amount );

            }
            else
            {
                float amount = baseVal - (float)baseUp;

                float4x4 pointMatrixUp = pointMatrices[baseUp];
                float4x4 pointMatrixDown = pointMatrices[baseDown];

                float3 pointUpPower = powers[baseUp];
                float3 pointDownPower = powers[baseDown];


                p0 = mul(pointMatrixUp, float4(0, 0, 0, 1)).xyz;
                p1 = mul(pointMatrixDown, float4(0, 0, 0, 1)).xyz;


                v0 = pointUpPower.x * normalize(mul(pointMatrixUp, float4(0, 0, 1, 0)).xyz);
                v1 = pointDownPower.y * normalize(mul(pointMatrixDown, float4(0, 0, 1, 0)).xyz);





                // Todo : make the /3 a uniform also
                float3 c0 = p0;
                float3 c1 = p0 + v0;
                float3 c2 = p1 - v1;
                float3 c3 = p1;
                float smooth = amount * amount * (3 - 2 * amount);

                float3 pos = cubicCurve(amount, c0, c1, c2, c3);

                float3 upPos = cubicCurve(amount + .001f, c0, c1, c2, c3);

                position = pos;
                direction = normalize((upPos - pos) * 1000);


                tangent = lerp(normalize(mul(pointMatrixUp, float4(0, 1, 0, 0)).xyz), normalize(mul(pointMatrixDown, float4(0, 1, 0, 0)).xyz), smooth);

                tangent = normalize(cross(direction, tangent));

                width = lerp(pointUpPower.z, pointDownPower.z, smooth);


            }

        }


        float3 cubicCurve(float t, float3 c0, float3 c1, float3 c2, float3 c3)
        {

            float s = 1 - t;

            float3 v1 = c0 * (s * s * s);
            float3 v2 = 3 * c1 * (s * s) * t;
            float3 v3 = 3 * c2 * s * (t * t);
            float3 v4 = c3 * (t * t * t);

            float3 value = v1 + v2 + v3 + v4;

            return value;

        }






        public void ArcLengthParameterization(float stepLength, float delta)
        {

            List<float> segmentLocations = new List<float>();
            List<float3> evenPoints = new List<float3>();
            List<float3> evenDirections = new List<float3>();
            List<float3> evenTangents = new List<float3>();
            List<float> evenWidths = new List<float>();
            List<float2> evenIDs = new List<float2>();



            GetCubicInformation(0, out p, out d, out t, out w, out id1);

            segmentLocations.Add(0);
            evenPoints.Add(p);
            evenDirections.Add(d);
            evenTangents.Add(t);
            evenWidths.Add(w);
            evenIDs.Add(id1);

            float3 prevPoint = p;

            totalCurveLength = 0;

            //float3 prevPoint = pointsAlongCurve[0];
            //float3 currPoint = pointsAlongCurve[0];
            float distSinceLastPoint = 0;

            int currentPoint = 0;
            float oDist = 0;

            // never a step so small it can't move val (or takes forever), never a dead curve
            if (!(delta >= 1e-6f)) delta = 1e-6f;
            if (!(stepLength > 1e-6f)) stepLength = 1e-6f;

            float val = 0;
            int safety = 0;
            while (val + delta <= 1 && safety++ < 2000000)
            {


                // step forward on our curve a lil baby bit
                val += delta;

                // Get our new Position
                GetCubicInformation(val, out p, out d, out t, out w, out id1);


                float dist = length(p - prevPoint);

                //
                distSinceLastPoint += dist;



                // if the lastPosition we've gone is too var, 
                // backtrack to correct location!
                if (distSinceLastPoint >= stepLength)
                {

                    // Getting the FULL step
                    float v3 = distSinceLastPoint - oDist;

                    // Getting how long it would be to our correct length
                    float v2 = stepLength - oDist;

                    // Getting that ratio
                    float amount = v2 / v3;

                    // stepping back
                    float lastPoint = val - delta;

                    float newVal = lastPoint + delta * amount;

                    // and then going forward by our new 'delta' amount
                    GetCubicInformation(newVal, out p2, out d2, out t2, out w2, out id2);

                    segmentLocations.Add(newVal);
                    evenPoints.Add(p2);
                    evenDirections.Add(d2);
                    evenTangents.Add(t2);
                    evenWidths.Add(w2);
                    evenIDs.Add(id2);

                    totalCurveLength += stepLength;


                    val = newVal;

                    // lets pray this is VERY close to 0....
                    //print( length( p2 - evenPoints[currentPoint]));

                    currentPoint++;

                    // set old info for next frame
                    prevPoint = p2;
                    oDist = 0;
                    distSinceLastPoint = 0;


                }
                else
                {
                    // set old info for next frame
                    prevPoint = p;
                    oDist = distSinceLastPoint;
                }


            }


            bakedDists = segmentLocations.ToArray();
            bakedPoints = new Vector3[evenPoints.Count];
            bakedDirections = new Vector3[evenPoints.Count];
            bakedTangents = new Vector3[evenPoints.Count];
            bakedNormals = new Vector3[evenPoints.Count];
            bakedWidths = new float[evenPoints.Count];
            bakedMatrices = new Matrix4x4[evenPoints.Count];
            bakedIDs = new Vector2[evenPoints.Count];
            int id = 0;

            // fallback for degenerate (zero / NaN) directions, e.g. a zero-scale control point
            Quaternion lastRotation = Quaternion.identity;
            bool warnedZeroDirection = false;

            foreach (float3 v in evenPoints)
            {

                bakedPoints[id] = evenPoints[id];
                bakedDirections[id] = evenDirections[id];
                bakedTangents[id] = evenTangents[id];
                bakedWidths[id] = evenWidths[id];
                bakedNormals[id] = -cross(evenDirections[id], evenTangents[id]);

                if (bakedDirections[id].sqrMagnitude > 1e-12f)
                {
                    lastRotation = Quaternion.LookRotation(bakedDirections[id], bakedNormals[id]);
                }
                else if (!warnedZeroDirection)
                {
                    Debug.LogWarning("Curve '" + gameObject.name + "' has a zero direction at baked point " + id + " (zero-scale or stacked control point?)", this);
                    warnedZeroDirection = true;
                }

                bakedMatrices[id].SetTRS(
                  bakedPoints[id],
                  lastRotation,
                  Vector3.one * bakedWidths[id]
                );

                bakedIDs[id] = evenIDs[id];
                id++;

            }

            bakedDistCount = bakedDists.Length;



            BakeChanged.Invoke(this);


        }


        /*
          API
        */


        // normalized dist along
        public float getEvenDistAlong(float v)
        {
            if (v >= 1) { v = 1; }
            if (v <= 0) { v = 0; }
            float segment = v * (float)(bakedPoints.Length - 1);
            float min = Mathf.Floor(segment);
            float max = Mathf.Ceil(segment);


            //print( segment - min );

            if (segment % 1 == 0 || min == max)
            {
                return bakedDists[(int)segment];
            }
            else
            {

                if ((int)min < 0)
                {
                    print("ERROR");
                    print(v);
                }
                else if ((int)max > bakedDists.Length - 1)
                {
                    print("erro2");
                    print(v);
                }
                float lerpVal = (segment - min);
                float evenDist = lerp(bakedDists[(int)min], bakedDists[(int)max], (segment - min));
                return evenDist;
            }

        }


        public Vector3 GetPositionFromValueAlongCurve(float v)
        {
            GetCubicInformation(getEvenDistAlong(v), out p, out d, out t, out w, out id1);
            return p;
        }

        public Vector3 GetPositionFromLengthAlongCurve(float v)
        {
            GetCubicInformation(getEvenDistAlong(v / totalCurveLength), out p, out d, out t, out w, out id1);
            return p;
        }



        public Vector3 GetRightFromValueAlongCurve(float v)
        {
            GetCubicInformation(getEvenDistAlong(v), out p, out d, out t, out w, out id1);
            return t;
        }

        public Vector3 GetRightFromLengthAlongCurve(float v)
        {
            GetCubicInformation(getEvenDistAlong(v / totalCurveLength), out p, out d, out t, out w, out id1);
            return t;
        }


        public Vector3 GetForwardFromValueAlongCurve(float v)
        {
            GetCubicInformation(getEvenDistAlong(v), out p, out d, out t, out w, out id1);
            return d;
        }

        public Vector3 GetForwardFromLengthAlongCurve(float v)
        {
            GetCubicInformation(getEvenDistAlong(v / totalCurveLength), out p, out d, out t, out w, out id1);
            return d;
        }



        public Vector3 GetUpFromValueAlongCurve(float v)
        {
            GetCubicInformation(getEvenDistAlong(v), out p, out d, out t, out w, out id1);
            return -normalize(cross(normalize(d), normalize(t)));
        }

        public Vector3 GetUpFromLengthAlongCurve(float v)
        {
            GetCubicInformation(getEvenDistAlong(v / totalCurveLength), out p, out d, out t, out w, out id1);
            print(d);
            print(t);
            print(cross(normalize(d), normalize(t)));
            return t;//-normalize(cross(normalize(d),normalize(t)));
        }



        public Quaternion GetRotationFromValueAlongCurve(float v)
        {
            GetCubicInformation(getEvenDistAlong(v), out p, out d, out t, out w, out id1);
            return Quaternion.LookRotation(d, -cross(d, t));
        }

        public Quaternion GetRotationFromLengthAlongCurve(float v)
        {
            GetCubicInformation(getEvenDistAlong(v / totalCurveLength), out p, out d, out t, out w, out id1);
            return Quaternion.LookRotation(d, -cross(d, t));
        }

        public float GetWidthFromValueAlongCurve(float v)
        {
            GetCubicInformation(getEvenDistAlong(v), out p, out d, out t, out w, out id1);
            return w;
        }

        public float GetWidthFromLengthAlongCurve(float v)
        {
            GetCubicInformation(getEvenDistAlong(v / totalCurveLength), out p, out d, out t, out w, out id1);
            return w;
        }

        public void SetTransformFromValueAlongCurve(float v, Transform transform)
        {
            GetCubicInformation(getEvenDistAlong(v), out p, out d, out t, out w, out id1);
            transform.position = p;
            transform.rotation = Quaternion.LookRotation(d, -cross(d, t));
        }


        public void SetTransformFromValueAlongCurve(float v, Transform transform, float widthMultiplier)
        {
            GetCubicInformation(getEvenDistAlong(v), out p, out d, out t, out w, out id1);
            transform.position = p;
            transform.rotation = Quaternion.LookRotation(d, -cross(d, t));
            transform.localScale = Vector3.one * w * widthMultiplier;
        }


        public void SetTransformFromLengthAlongCurve(float v, Transform transform)
        {
            GetCubicInformation(getEvenDistAlong(v / totalCurveLength), out p, out d, out t, out w, out id1);
            transform.position = p;
            transform.rotation = Quaternion.LookRotation(d, -cross(d, t));
        }

        public Vector3 GetOffsetPositionFromValueAlongCurve(float v, float x, float y)
        {
            GetCubicInformation(getEvenDistAlong(v), out p, out d, out t, out w, out id1);
            return p + t * x - cross(d, t) * y;
        }


        public Vector3 GetOffsetPositionFromLengthAlongCurve(float v, float x, float y)
        {
            GetCubicInformation(getEvenDistAlong(v / totalCurveLength), out p, out d, out t, out w, out id1);
            return p + t * x - cross(d, t) * y;
        }

        public float GetCurveValueFromLengthAlongCurve(float v)
        {
            return getEvenDistAlong(v / totalCurveLength);
        }

        public float GetCurveValueFromValueAlongCurve(float v)
        {
            return getEvenDistAlong(v);
        }

        public float GetCurveLengthFromLengthAlongCurve(float v)
        {
            return getEvenDistAlong(v / totalCurveLength) * totalCurveLength;
        }

        public float GetCurveLengthFromValueAlongCurve(float v)
        {
            return getEvenDistAlong(v) * totalCurveLength;
        }


        public void GetDataFromValueAlongCurve(float v, out float3 pos, out float3 fwd, out float3 up, out float3 rit, out float scale)
        {
            GetCubicInformation(getEvenDistAlong(v), out pos, out fwd, out rit, out scale, out id1);
            up = -cross(fwd, rit);
        }


        public void GetDataFromValueAlongCurve(float v, out float3 pos, out float3 fwd, out float3 up, out float3 rit, out float scale, out float2 idd)
        {
            GetCubicInformation(getEvenDistAlong(v), out pos, out fwd, out rit, out scale, out idd);
            up = -cross(fwd, rit);
        }





        public void GetDataFromCurvePoint(float v, out float3 pos, out float3 fwd, out float3 up, out float3 rit, out float scale)
        {
            GetCubicInformation(v, out pos, out fwd, out rit, out scale, out id1);
            up = -cross(fwd, rit);
        }



        public void GetDataFromLengthAlongCurve(float v, out float3 pos, out float3 fwd, out float3 up, out float3 rit, out float scale)
        {

            GetCubicInformation(getEvenDistAlong(v / totalCurveLength), out pos, out fwd, out rit, out scale, out id1);
            up = -cross(fwd, rit);
        }


        public float GetCurveEstimatedLength()
        {

            float totalLength = 0;
            int count = positions.Count - 1;
            if (closed) { count++; }
            for (int i = 0; i < count; i++)
            {
                totalLength += GetSectionEstimatedLength(i);
            }

            return totalLength;

        }
        public float GetSectionEstimatedLength(int id)
        {
            float3 p1 = positions[id];
            float3 p2 = positions[id] + rotations[id] * float3(0, 0, 1) * powers[id].x;
            int idUp = (id + 1) % positions.Count;
            float3 p3 = positions[idUp] - rotations[idUp] * float3(0, 0, 1) * powers[idUp].y;
            float3 p4 = positions[idUp];

            return length(p2 - p1) + length(p3 - p2) + length(p4 - p3);

        }

        public void SetBakingParameters()
        {
            float length = GetCurveEstimatedLength();

            int res = Mathf.Max(1, bakingStepResolution);
            stepLength = length / (float)res;

            /*
             * stepResolution is a step in CURVE PARAMETER (0-1), not in metres. It used to be
             * stepLength / bakingPrecision, i.e. world length based : a short curve or a high
             * resolution made it microscopic, millions of loop steps, and once it fell under
             * float precision near 1 the bake loop never ended (editor freeze). A long curve
             * made it huge and the bake sloppy. Now it's the same for any size curve :
             * resolution * precision samples, capped at 50k so a bake stays quick.
             */
            stepResolution = Mathf.Clamp(1f / (res * Mathf.Max(1f, bakingPrecision)), 2e-5f, 1e-2f);

        }

        public ComputeBuffer GetEvenPointTransformBuffer()
        {


            // THANK U PASTORAL MAC
            ComputeBuffer buffer = new ComputeBuffer(bakedMatrices.Length, sizeof(float) * 16);
            buffer.SetData(bakedMatrices);

            return buffer;

        }


        // id1, id2, lerpVal
        public Vector3 GetClosestPointData(Vector3 point)
        {


            float closestDist = 1000000;
            int closestID = -10;
            for (int i = 0; i < bakedPoints.Length; i++)
            {

                float dist = (bakedPoints[i] - point).magnitude;
                if (dist < closestDist)
                {
                    closestDist = dist;
                    closestID = i;
                }

            }


            int secondClosestID = closestID;
            float secondClosestDistance = 1000;

            if (closestID > 0)
            {

                float dist = (bakedPoints[closestID - 1] - point).magnitude;
                if (dist < secondClosestDistance)
                {
                    secondClosestID = closestID - 1;
                    secondClosestDistance = dist;
                }
            }

            if (closestID < bakedPoints.Length - 1)
            {

                float dist = (bakedPoints[closestID + 1] - point).magnitude;
                if (dist < secondClosestDistance)
                {
                    secondClosestID = closestID + 1;
                    secondClosestDistance = dist;
                }

            }


            /// project point onto line between two points;
            /// 
            Vector3 p1 = bakedPoints[closestID];
            Vector3 p2 = bakedPoints[secondClosestID];

            Vector3 dir = (p2 - p1).normalized;
            Vector3 p1ToP = point - p1;
            Vector3 projectedPoint = p1 + dir * Vector3.Dot(p1ToP, dir);


            Vector3 p1ToP2 = p2 - p1;
            Vector3 p1ToProjectedPoint = projectedPoint - p1;
            float lerpVal = (p1ToProjectedPoint).magnitude / (p1ToP2).magnitude;

            if (closestID == secondClosestID)
            {
                lerpVal = 0;
            }




            return new Vector3(closestID, secondClosestID, lerpVal);



        }



    }

    /*
    EVENTS
    */
    [System.Serializable]
    public class CurveEvent : UnityEvent<Curve>
    {
    }
}










