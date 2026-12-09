using UnityEditor;
using UnityEngine;

/*

    Hierarchy right click > Place At Game Camera

    Puts the selected objects where the camera the Game view is showing is ( its position and rotation ) : the
    enabled camera drawing to the screen with the highest depth. Undoable.

*/
public static class PlaceAtGameCamera
{
    // priority 10 - 49 puts it in the hierarchy's right click menu
    [MenuItem( "GameObject/Place At Game Camera" , false , 22 )]
    static void Place( MenuCommand command )
    {
        var cam = GameCamera();
        if ( cam == null ) return;

        // ( right click : once for each selected object. The top menu : no object given, so all of them )
        var go = command.context as GameObject;
        foreach ( var g in go != null ? new[] { go } : Selection.gameObjects ) {
            Undo.RecordObject( g.transform , "Place At Game Camera" );
            g.transform.SetPositionAndRotation( cam.transform.position , cam.transform.rotation );
        }
    }

    [MenuItem( "GameObject/Place At Game Camera" , true )]
    static bool CanPlace() => Selection.activeGameObject != null && GameCamera() != null;

    // the one the Game view's showing : drawing to the screen, the highest depth ( drawn last, on top )
    static Camera GameCamera()
    {
        Camera best = null;

        foreach ( var cam in Camera.allCameras ) {
            if ( cam.targetTexture != null || cam.cameraType != CameraType.Game ) continue;
            if ( best == null || cam.depth > best.depth ) best = cam;
        }

        return best;
    }
}
