using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SRStudios.Tools{
[ExecuteInEditMode]
public class BathTub : MonoBehaviour
{
    public bool Blood;
    public bool DeadBody_1, DeadBody_2, DeadBody_3;
    public GameObject BloodObj;
    public GameObject Body_1, Body_2, Body_3;
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        //............blood.........//

        if (BloodObj != null)
        {
            BloodObj.SetActive(Blood);
        }

        //.........dead body.................//

        if (Body_1 != null)
        {
            Body_1.SetActive(DeadBody_1);
        }

        if (Body_2 != null)
        {
            Body_2.SetActive(DeadBody_2);
        }

        if (Body_3 != null)
        {
            Body_3.SetActive(DeadBody_3);
        }
    }
}
}
