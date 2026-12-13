using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public class quitgame : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
        void Update()
    {
        if (GameInput.UI.Quit.WasPressedThisFrame())
        {
            Application.Quit();
            Debug.Log("已退出游戏！");
        }
    }
}
