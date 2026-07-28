// Created by Creatus
// Creatus Movement Pack - Script used to apply a force on an object in a certain direction
//https://linktr.ee/creatus.dev (this is not mandatory)
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//How it works: choose if you want to use this script as a speeder or a jumper by checking the right bool and assign the speed at which you wan the player to be affected

public class Speeder : MonoBehaviour
{
    public bool speeder = false, jumper = false;
    public float speed = 500f;
    public float jump = 500f;


    void OnTriggerStay(Collider other)
    {
        if (other.gameObject.tag == "Player")
        {
            if (speeder)
            {
                Debug.Log("plop");
                other.GetComponent<Rigidbody>().AddForce(transform.up * speed); //forward, up or right it depends on object transform axis
            }
            if (jumper)
            {
                other.GetComponent<Rigidbody>().AddForce(transform.up * jump);  //forward, up or right it depends on object transform axis
            }

        }
    }
   
}

