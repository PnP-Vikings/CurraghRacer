using FMOD.Studio;
using FMODUnity;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static Unity.Collections.AllocatorManager;

public class LabourerAudio : MonoBehaviour
{
    [SerializeField] StudioEventEmitter labourerFootsteps;
    [SerializeField] PlayerObject playerObject;
    [System.NonSerialized] public EventInstance blockDrop;
    private void Start()
    {
        blockDrop = RuntimeManager.CreateInstance("event:/Construction Site/Block Drop");
    }

    private void Update()
    {
        if (playerObject != null)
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
}
