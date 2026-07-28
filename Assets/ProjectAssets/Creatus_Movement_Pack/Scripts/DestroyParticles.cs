// Created by Creatus
// Creatus Movement Pack - Script used to destroy a particle that has been instantiated.
//https://linktr.ee/creatus.dev (this is not mandatory)

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DestroyParticles : MonoBehaviour
{
    [Header("----------Destroy Time----------")]
    public float destroyTime;
    // Update is called once per frame
    void Update()
    {
        Destroy(gameObject, destroyTime);
    }
}
