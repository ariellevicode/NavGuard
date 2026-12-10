namespace NavGuard.MathCore;

public readonly struct Quaternion
{
    private const double Epsilon = 1e-12;
    public double W { get; }
    public double X { get; }
    public double Y { get; }
    public double Z { get; }

    public Quaternion(double w, double x, double y, double z)
    {
        this.W = w;
        this.X = x;
        this.Y = y;
        this.Z = z;
    }
    public static Quaternion Identity
    {
        get
        {
            return new Quaternion(1.0, 0.0, 0.0, 0.0);
        }
    }
    public double Norm()
    {
        return Math.Sqrt((this.W * this.W) + (this.X * this.X) + (this.Y * this.Y) + (this.Z * this.Z));
    }
    public Quaternion Normalize()
    {
        double length = this.Norm();
        if (length < Epsilon)
            return Quaternion.Identity;
        return new Quaternion(this.W / length, this.X / length, this.Y / length, this.Z / length);
    }

    // so that when we write q1 * q2 it will give us the quaterion multiplication
    public static Quaternion operator *(Quaternion a , Quaternion b)
    {
        double w = (a.W * b.W) - (a.X * b.X) - (a.Y * b.Y) - (a.Z * b.Z);
        double x = (a.W * b.X) + (a.X * b.W) + (a.Y * b.Z) - (a.Z * b.Y);
        double y = (a.W * b.Y) - (a.X * b.Z) + (a.Y * b.W) + (a.Z * b.X);
        double z = (a.W * b.Z) + (a.X * b.Y) - (a.Y * b.X) + (a.Z * b.W);

        return new Quaternion(w, x, y, z);
    }

    public Quaternion Conjugate()
    {
        return new Quaternion(this.W, -this.X, -this.Y, -this.Z);
    }
     public Vector3D RotateVector(Vector3D v)
    {
        Quaternion p = new Quaternion(0.0,v.X,v.Y,v.Z);

        Quaternion pRotated = this * p * this.Conjugate();

        return new Vector3D(pRotated.X,pRotated.Y,pRotated.Z);

    }

    public Quaternion Integrate(Vector3D omega, double dt)
    {
        Vector3D deltaTheta =  (omega * dt) ;
        double angle = deltaTheta.Norm();

        Quaternion deltaQ;
        if (angle < Epsilon) // when angle is tiny cos(angle) ≈ 1 , sin(x) ≈ x
        {
            deltaQ = new Quaternion(1.0 ,deltaTheta.X /2.0 
                                        ,deltaTheta.Y /2.0,
                                         deltaTheta.Z / 2.0);
        }
        else
        {
            double halfAngle = angle/2;
            double halfCos = Math.Cos(halfAngle);
            double halfSin = Math.Sin(halfAngle);
            Vector3D axis = deltaTheta * (1.0 / angle); // same as deltaTheta / angle (we just dont have an / operator for Vector 3d yet)
            deltaQ = new Quaternion(halfCos,
                        axis.X * halfSin,
                        axis.Y * halfSin,
                        axis.Z * halfSin);
        }
        Quaternion result = this * deltaQ;
        return result.Normalize();


    }
    public Matrix ToRotationMatrix()
    {
        double ww = W * W, xx = X * X, yy = Y * Y, zz = Z * Z;
        double xy = X * Y, xz = X * Z, yz = Y * Z;
        double wx = W * X, wy = W * Y, wz = W * Z;

        double[,] result = new double[3, 3];

        result[0, 0] = ww + xx - yy - zz;
        result[0, 1] = 2 * (xy - wz);
        result[0, 2] = 2 * (xz + wy);

        result[1, 0] = 2 * (xy + wz);
        result[1, 1] = ww - xx + yy - zz;
        result[1, 2] = 2 * (yz - wx);

        result[2, 0] = 2 * (xz - wy);
        result[2, 1] = 2 * (yz + wx);
        result[2, 2] = ww - xx - yy + zz;

        return new Matrix(result);
    }



}

