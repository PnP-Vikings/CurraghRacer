using FMOD.Studio;
using FMODUnity;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LabourerAudio : MonoBehaviour
{
    [SerializeField] StudioEventEmitter labourerFootsteps;
    [SerializeField] PlayerObject playerObject;

    private void Update()
    {
        if (playerObject.isMoving)
        {
            labourerFootsteps.SetParameter("Labourer Footsteps Volume", 1f, false);
        }
        else
        {
            labourerFootsteps.SetParameter("Labourer Footsteps Volume", 0f, false);
        }
    }
}
