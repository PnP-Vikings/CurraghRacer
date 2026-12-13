using FMOD.Studio;
using FMODUnity;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LabourerAudio : MonoBehaviour
{
    private PLAYBACK_STATE footstepsPlaybackState;
    [System.NonSerialized] public EventInstance labourerFootsteps;
    Transform playerTransform;
    Rigidbody playerRigidbody;

    [SerializeField] GameObject playerObject;
    private void Start()
    {
        labourerFootsteps = RuntimeManager.CreateInstance("event:/Construction Site/Footsteps On Rubble 2D");
        //labourerFootsteps.set3DAttributes(FMODUnity.RuntimeUtils.To3DAttributes(playerTransform, playerRigidbody));
    }

    public void LabourerFootsteps()
    {
        labourerFootsteps.getPlaybackState(out footstepsPlaybackState);

        if (footstepsPlaybackState == PLAYBACK_STATE.STOPPING | footstepsPlaybackState == PLAYBACK_STATE.STOPPED)
        {
            if (playerTransform != null & playerRigidbody != null)
            {
                Debug.Log("playerTransform & playerRigidbody found - AudioDebug");
                Debug.Log(playerTransform.position);
            }
            else
            {
                Debug.Log("playerTransform & playerRigidbody not found - AudioDebug");
            }
            labourerFootsteps.start();
            //labourerFootsteps.set3DAttributes(FMODUnity.RuntimeUtils.To3DAttributes(playerTransform, playerRigidbody));
            //FMODUnity.RuntimeManager.AttachInstanceToGameObject(labourerFootsteps, playerTransform, playerRigidbody);
        }

        //if (AudioManager.instance != null)
        //{
        //    Debug.Log("AudioManager Found - AudioDebug");
        //    AudioManager.instance.labourerFootsteps.start();
        //}
    }

    private void Update()
    {
        playerTransform = playerObject.GetComponent<Transform>();
        playerRigidbody = playerObject.GetComponent<Rigidbody>();
        //labourerFootsteps.set3DAttributes(FMODUnity.RuntimeUtils.To3DAttributes(playerTransform, playerRigidbody));
        FMODUnity.RuntimeManager.AttachInstanceToGameObject(labourerFootsteps, playerTransform, playerRigidbody);
    }

    //private void Update()
    //{
    //    playerTransform = playerObject.GetComponent<Transform>();
    //    //playerRigidbody = playerObject.GetComponent<Rigidbody>();

    //    if (playerTransform != null)
    //    {
    //        Debug.Log("Player Transform found - AudioDebug");
    //    }
    //    else
    //    {
    //        Debug.Log("Player Transform not found - AudioDebug");
    //    }

    //    //if (playerRigidbody != null)
    //    //{
    //    //    Debug.Log("Player RigidBody found - AudioDebug");
    //    //}
    //    //else
    //    //{
    //    //    Debug.Log("Player RigidBody not found - AudioDebug");
    //    //}

    //    //labourerFootsteps.set3DAttributes(FMODUnity.RuntimeUtils.To3DAttributes(playerTransform, playerRigidbody));
    //    labourerFootsteps.set3DAttributes(FMODUnity.RuntimeUtils.To3DAttributes(playerTransform));
    //}


}
