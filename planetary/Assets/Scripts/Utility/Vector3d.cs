using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct Vector3d
{
    public double x, y, z;

    public static Vector3d zero => new(0, 0, 0);

    public Vector3d(double x, double y, double z) { this.x = x; this.y = y; this.z = z; }
    public Vector3d(Vector3 v) { x = v.x; y = v.y; z = v.z; }

    public double Magnitude => Math.Sqrt(x * x + y * y + z * z);

    public static Vector3d operator +(Vector3d a, Vector3d b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
    public static Vector3d operator -(Vector3d a, Vector3d b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
    public static explicit operator Vector3(Vector3d v) => new((float)v.x, (float)v.y, (float)v.z);

    public static Vector3d operator *(Vector3d a, double b)
    => new(a.x * b, a.y * b, a.z * b);

    public static Vector3d operator *(double a, Vector3d b)
        => new(a * b.x, a * b.y, a * b.z);

    public static Vector3d operator /(Vector3d a, double b)
    => new(a.x / b, a.y / b, a.z / b);
}