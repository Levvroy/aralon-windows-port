// Taruh di Assets/. Memaksa System.dll dan System.Core.dll ikut ke build shell.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class PortShell : MonoBehaviour
{
    void Start()
    {
        var uri = new Uri("http://localhost/");
        var set = new HashSet<string>(new[] { uri.Host });
        Debug.Log("PortShell OK " + Application.unityVersion + " " + set.Count(s => s.Length > 0));
    }
}
