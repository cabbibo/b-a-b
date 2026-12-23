using System.Collections.Generic;
using UnityEngine;

// QuillGPUCook's hidden list of cooked collision meshes : holding them stops Unity unloading them ( and their cooked
// data ) between scenes + play mode , and a hidden object keeps the list through recompiles
public class QuillGPUCooked : ScriptableObject
{
    public List<Mesh> meshes = new();
}
