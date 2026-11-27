using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct Vector3d
{
    public double x, y, z;

    public Vector3d(double x, double y, double z) { this.x = x; this.y = y; this.z = z; }
    public Vector3d(Vector3 v) { x = v.x; y = v.y; z = v.z; }

    public double Magnitude => Math.Sqrt(x * x + y * y + z * z);

    public static Vector3d operator +(Vector3d a, Vector3d b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
    public static Vector3d operator -(Vector3d a, Vector3d b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
    public static explicit operator Vector3(Vector3d v) => new((float)v.x, (float)v.y, (float)v.z);
}