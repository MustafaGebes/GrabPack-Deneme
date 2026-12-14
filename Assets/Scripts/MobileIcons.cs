using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MobileIcons : MonoBehaviour
{

    public bool isMobile;

    public GameObject MobileControls;

    public HandManager handmanager;

    // Start is called before the first frame update
    void Start()
    {
        if (isMobile)
        {
            if (handmanager != null && handmanager.hasGrabPack == true)
            {
                if (MobileControls != null) MobileControls.SetActive(true);

            }
            else
            {
                if (MobileControls != null) MobileControls.SetActive(false);

            }
        }
        else
        {
            if (MobileControls != null) MobileControls.SetActive(false);
        }
    }

    public void UpdateMobileIcons()
    {
        MobileControls.SetActive(true);

    }
}
