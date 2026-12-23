using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

using WrenUtils;

[ExecuteAlways]
public class RingSetParticles : MonoBehaviour
{



    public int count;

    [Range(0,1)]
    public float inRaceValue;
    public bool setFromRace;

    public float _ParticleSize;
    public float _StreamWidth;
    public float _StreamHeight;

    
    public RingSet race;
    public Race leanRace;   // the new Race , used instead of race when set
    List<Transform> Rings => leanRace != null ? leanRace.rings : race.rings;
    public ComputeShader shader;

    public ComputeBuffer ringBuffer;
    public int ringBufferCount;
    public ComputeBuffer particleBuffer;


    public Material particleMaterial;
    public int numGroups;
    public uint numThreads;

    private MaterialPropertyBlock mpb;


    public bool started;
    public float startTime;
    public float endTime;

    void OnEnable(){

        if( race == null && leanRace == null ){ return; }
        if( Rings.Count == 0 ){ return; }

        ringBufferCount = leanRace != null ? leanRace.PathCount : Rings.Count; // ( a Race with points : one each )
        ringBuffer = new ComputeBuffer( ringBufferCount , sizeof(float) * 14 );


        particleBuffer = new ComputeBuffer( count , sizeof(float) * 8 );

        UpdateRingBuffer();



    }


    void OnDisable(){
        if( ringBuffer     != null ){ringBuffer.Dispose();}
        if( particleBuffer != null ){particleBuffer.Dispose();}
    }

    // each ring : position , forward , index , 0 , then the path's handles : leaving it , and coming into it
    public float[] ringFloats;
    public void UpdateRingBuffer(){

            ringFloats = new float[ ringBufferCount * 14];

        int index = 0;

        for(int i = 0; i < ringBufferCount; i++ ){

            Vector3 pos , fwd , outC , inC;
            Vector3 c1, c2;
            if( leanRace != null ){ leanRace.PathEntry( i , out pos , out fwd , out outC , out inC ); }
            else{
                pos = Rings[i].position; fwd = Rings[i].forward;
                outC = pos; inC = pos;
                if( i < ringBufferCount - 1 ){ Controls( i , out c1 , out c2 ); outC = c1; }
                if( i > 0 ){ Controls( i - 1 , out c1 , out c2 ); inC = c2; }
            }

            ringFloats[index++] = pos.x;
            ringFloats[index++] = pos.y;
            ringFloats[index++] = pos.z;
            ringFloats[index++] = fwd.x;
            ringFloats[index++] = fwd.y;
            ringFloats[index++] = fwd.z;
            ringFloats[index++] = i;
            ringFloats[index++] = 0;

            ringFloats[index++] = outC.x; 
            ringFloats[index++] = outC.y; 
            ringFloats[index++] = outC.z; 
            ringFloats[index++] = inC.x; 
            ringFloats[index++] = inC.y; 
            ringFloats[index++] = inC.z; 

        }

        ringBuffer.SetData(ringFloats);

    }

    // the handles of the path from ring i to the next ( a Race's can be bent )
    void Controls( int i , out Vector3 c1 , out Vector3 c2 ){
        if( leanRace != null ){ leanRace.Controls( i , out c1 , out c2 ); }
        else{ Race.DefaultControls( Rings[i] , Rings[i+1] , out c1 , out c2 ); }
    }

    public void Begin(){
        // ( the path as it is now : remade if it's got more or fewer points )
        if( leanRace != null && ringBuffer != null && leanRace.PathCount != ringBufferCount ){ OnDisable(); OnEnable(); }
        if( ringBuffer != null ){ UpdateRingBuffer(); }
        startTime = Time.time;
        started = true;
    }

    public void End(){
        endTime = Time.time;
        started = false;
    }


  public void Update(){


    if( started ){

      if( setFromRace ){
          inRaceValue = leanRace != null ? leanRace.inRaceVal : race.inRaceVal;
      }

        if( particleBuffer != null  && ringBuffer != null){

            uint y; uint z;
            shader.GetKernelThreadGroupSizes(0, out numThreads , out y, out z);
           



          // print( God.instance.terrainData.heightmapTexture  );
          // print( God.instance.terrainData.size  );
           
            shader.SetBuffer( 0, "_RingBuffer" , ringBuffer );
            shader.SetBuffer( 0, "_ParticleBuffer" , particleBuffer );
            shader.SetInt("_Count", count);
            shader.SetInt("_RingBufferCount", ringBufferCount);
            shader.SetFloat("_InRaceValue", inRaceValue);
            shader.SetFloat("_StreamWidth",_StreamWidth );
            shader.SetFloat("_StreamHeight",_StreamHeight );




            //wing.bird.SetBirdParameters( shader );

            numGroups = (count+((int)numThreads-1))/(int)numThreads;
            shader.Dispatch( 0,numGroups ,1,1);

            if( mpb == null ){
                mpb = new MaterialPropertyBlock();
            }
             mpb.SetBuffer("_ParticleBuffer", particleBuffer );
             mpb.SetFloat("_ParticleSize", _ParticleSize );


            if( God.wren ){
                God.wren.state.SetStateMPB(mpb);
            }

            // Graphics.DrawProcedural( featherDebugMaterial ,  new Bounds(transform.position, Vector3.one * 5000), MeshTopology.Triangles,totalFeathers * 3 * 2 , 1, null, mpb, ShadowCastingMode.Off, true, LayerMask.NameToLayer("Debug"));
              Graphics.DrawProcedural( particleMaterial ,  new Bounds(transform.position, Vector3.one * 5000), MeshTopology.Triangles,count * 3 * 2 , 1, null, mpb, ShadowCastingMode.TwoSided, true, gameObject.layer);
       
       
        }



    }

  }


}
