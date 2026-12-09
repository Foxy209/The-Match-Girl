using System;
using UnityEngine;

public class cursor : MonoBehaviour
{
    [Header("Cursor locked")]
    [SerializeField] private bool Lock;
    
    [Header("Cursor unlocked")]
    [SerializeField] private bool UnLock;


    private void Awake()
    {
        if (Lock)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        if (UnLock)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
