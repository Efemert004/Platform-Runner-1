// Created by Creatus
// Creatus Movement Pack - Script used to move a platform in a certain direction for a certain distance.
//https://linktr.ee/creatus.dev (this is not mandatory)

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MoveObstacles : MonoBehaviour
{
	public float distance = 5f; //Distance that moves the object
	public bool XMovement = true; //If the movement is horizontal on X
	public bool YMovement = false; //If the movement is horizontal on Y
	public bool ZMovement = false; //If the movement is Vertical
	public float speed = 3f;
	public float offset = 0f; //If yo want to modify the position at the start 

	private bool isForward = true; //If the movement is out
	private Vector3 startPos;

	void Awake()
	{
		startPos = transform.position;
		if (XMovement)
		{
			transform.position += Vector3.right * offset;
		}
		if (YMovement)
		{
			transform.position += Vector3.forward * offset;
		}
		if (ZMovement)
		{
			transform.position += Vector3.up * offset;
		}
	}

	// Update is called once per frame
	void Update()
	{
		if (XMovement)
		{
			if (isForward)
			{
				if (transform.position.x < startPos.x + distance)
				{
					transform.position += Vector3.right * Time.deltaTime * speed;
				}
				else
					isForward = false;
			}
			else
			{
				if (transform.position.x > startPos.x)
				{
					transform.position -= Vector3.right * Time.deltaTime * speed;
				}
				else
					isForward = true;
			}
		}
		if (YMovement)
		{
			if (isForward)
			{
				if (transform.position.z < startPos.z + distance)
				{
					transform.position += Vector3.forward * Time.deltaTime * speed;
				}
				else
					isForward = false;
			}
			else
			{
				if (transform.position.z > startPos.z)
				{
					transform.position -= Vector3.forward * Time.deltaTime * speed;
				}
				else
					isForward = true;
			}
		}
		if (ZMovement)
		{
			if (isForward)
			{
				if (transform.position.y < startPos.y + distance)
				{
					transform.position += Vector3.up * Time.deltaTime * speed;
				}
				else
					isForward = false;
			}
			else
			{
				if (transform.position.y > startPos.y)
				{
					transform.position -= Vector3.up * Time.deltaTime * speed;
				}
				else
					isForward = true;
			}
		}

	}
}
