// Created by Creatus
// Creatus Movement Pack - Script used to move pendulum objects.
//https://linktr.ee/creatus.dev (this is not mandatory)

using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class Pendulum : MonoBehaviour
{
	public float speed = 1.5f;
	public float limit = 75f; //Limit in degrees of the movement
	public bool randomStart = false; //If you want to modify the start position
	public bool X = true, Y = false, Z = false; //If the rotation on X,Y or Z
	private float random = 0;

	// Start is called before the first frame update
	void Awake()
	{
		if (randomStart)
			random = Random.Range(0f, 1f);
	}

	// Update is called once per frame
	void Update()
	{
		float angle = limit * Mathf.Sin(Time.time + random * speed);
		if (X)
		{
			transform.localRotation = Quaternion.Euler(angle, 0, 0);
		}
		if (Y)
		{
			transform.localRotation = Quaternion.Euler(0, angle, 0);
		}
		if (Z)
		{
			transform.localRotation = Quaternion.Euler(0, 0, angle);
		}
	}
}
