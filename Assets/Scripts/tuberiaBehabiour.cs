using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

public class tuberiaBehabiour : MonoBehaviour
{
     Animator animator;
  
    public BoxCollider2D trigger;
    public float timer = 5;

    private void Start()
    {
        animator = GetComponent<Animator>();
      
    }
    // Update is called once per frame
    void Update()
    {
        timer -= Time.deltaTime;
        if (timer < 0)
        {
            gameObject.tag = "null";
        }
        AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
        if (stateInfo.IsName("Arde"))
              trigger.enabled = true;
        else trigger.enabled = false;
    }
   

    /* private void OnCollisionStay2D(Collision2D collision)
     {
         AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
         if (stateInfo.IsName ("Arde") && collision.gameObject.tag == "Player") 
         {
             Destroy(collision.gameObject);
         }
     }*/

    private void OnTriggerEnter2D(Collider2D collision)
    {
        AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
        if (stateInfo.IsName("Arde") && collision.gameObject.tag == "Player")
        {
            gameObject.tag = "HAZARDS";
            timer = 1;
        }
       
    }

}
