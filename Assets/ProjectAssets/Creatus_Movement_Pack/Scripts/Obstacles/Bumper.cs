// Created by Creatus
// Creatus Movement Pack - Script used to apply force on collision.
//https://linktr.ee/creatus.dev (this is not mandatory)

using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class Bumper : MonoBehaviour
{
	public float force = 40f; //Force 40000f
	public float stunTime = 0.5f;
	private Vector3 hitDir;

	void OnCollisionEnter(Collision collision)
	{
		foreach (ContactPoint contact in collision.contacts)
		{
			Debug.DrawRay(contact.point, contact.normal, Color.white);
			if (collision.gameObject.tag == "Player")
			{
				hitDir = contact.normal;
				Rigidbody playerRigidbody = collision.gameObject.GetComponent<Rigidbody>();
				playerRigidbody.AddForce(-hitDir * force, ForceMode.Impulse);
				// You can also use the following line to set the player's velocity directly:
				// playerRigidbody.velocity = -hitDir * force;
				return;
			}
		}
	}
}
