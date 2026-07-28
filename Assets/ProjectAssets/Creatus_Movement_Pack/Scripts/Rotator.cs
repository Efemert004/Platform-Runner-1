// Created by Creatus
// Creatus Movement Pack - Script used to rotate any 3d object in any 3d axis in real time
//https://linktr.ee/creatus.dev (this is not mandatory)

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Rotator : MonoBehaviour
{
    public int X, Y, Z;
    void Update()
    {
       transform.Rotate (new Vector3(X, Y, Z) * Time.deltaTime); 
    }
}
