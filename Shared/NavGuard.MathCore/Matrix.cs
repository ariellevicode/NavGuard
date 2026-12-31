using System.Globalization;
using System.Text;


namespace NavGuard.MathCore;
public class Matrix
{
    private readonly double[] data;
   public int Rows { get; }
    public int Cols { get; }
    
    public Matrix(int rows, int cols)
    {
        if (rows <= 0)
            throw new ArgumentOutOfRangeException(nameof(rows), "Rows must be positive.");
        if (cols <= 0)
            throw new ArgumentOutOfRangeException(nameof(cols), "Cols must be positive.");

        this.Rows = rows;
        this.Cols = cols;
        this.data = new double[rows * cols];
    }

    public Matrix(double[,] values)
    {
        int rows = values.GetLength(0);
        int cols = values.GetLength(1);

        
        if (rows <= 0)
            throw new ArgumentOutOfRangeException(nameof(values), "Rows must be positive.");
        if (cols <= 0)
            throw new ArgumentOutOfRangeException(nameof(values), "Cols must be positive.");

        this.Rows = rows;
        this.Cols = cols;
        this.data = new double[rows * cols];

        
        for (int i = 0; i < rows; i++)
        {
            for (int j = 0; j < cols; j++)
            {
                this.data[i * cols + j] = values[i, j];
            }
        }
    }

    private int IndexOf(int row, int col)
    {
        if (row < 0 || row >= this.Rows)
            throw new IndexOutOfRangeException();
        if (col < 0 || col >= this.Cols)
            throw new IndexOutOfRangeException();
        return row * this.Cols + col;
    }

    
    public double this[int row, int col]
    {
        get { return this.data[IndexOf(row, col)]; }

        set { this.data[IndexOf(row, col)] = value; }
    }

    public static Matrix FromColumn(Vector3D v)
    {
        Matrix result = new Matrix(3,1);
        result[0,0] = v.X;
        result[1,0] = v.Y;
        result[2,0] = v.Z;
        return result;
    }
    public Vector3D ToVector3D()

    {
        if (Rows != 3 || Cols != 1)
            throw new InvalidOperationException($"ToVector3D needs a 3x1 matrix, got {Rows}x{Cols}.");
        Vector3D result = new Vector3D(this[0,0],this[1,0],this[2,0]);
        return result;
    }

     public static Matrix Skew(Vector3D v)
    {
        Matrix result = new Matrix(new double[,]
            {
                {0,-v.Z,v.Y},
                {v.Z,0,-v.X},
                {-v.Y,v.X,0},
            });
        return result;
    } 
    
    
    public bool ApproxEquals(Matrix other, double tolerance = 1e-9)
    {
        if (this.Cols != other.Cols || this.Rows != other.Rows)
            return false;
        for (int i = 0 ; i< this.data.Length ; i++)
        {
            if (!(Math.Abs(this.data[i] - other.data[i]) <= tolerance))
                return false;
        }
        return true;
    }
     public static Matrix Identity(int size)
    {
        Matrix result = new Matrix(size, size);
        for (int i = 0; i < size; i++)
            result.data[i * size + i] = 1.0;   // only the diagonal
        return result;
    }

    public static Matrix operator +(Matrix a,Matrix b)
    {
        RequireSameSize(a , b , "+");
        Matrix result = new Matrix(a.Rows, a.Cols);
        for (int i = 0 ; i < a.data.Length ; i++)
            result.data[i] = a.data[i] + b.data[i];
         return result;
    }
    public static Matrix operator -(Matrix a,Matrix b)
    {
        RequireSameSize(a , b , "-");
        Matrix result = new Matrix(a.Rows, a.Cols);
        for (int i = 0 ; i < a.data.Length ; i++)
            result.data[i] = a.data[i] - b.data[i];
         return result;
    }

    public static Matrix operator *(Matrix m, double scalar)
    {
        Matrix result = new Matrix(m.Rows, m.Cols);
        for (int k = 0; k < m.data.Length; k++)
            result.data[k] = m.data[k] * scalar;
        return result;
    }

    public static Matrix operator *(double scalar, Matrix m) // so that  2.0 * m  also works not only  m * 2.0
    {
        return m * scalar;
    }

    public static Matrix operator *(Matrix a,Matrix b)
    {
         if (a.Cols != b.Rows)
            throw new ArgumentException(
                $"cant multiply {a.Rows}x{a.Cols} by {b.Rows}x{b.Cols}: inner sizes are different.");
        int inner = a.Cols;  // shared length (= b.Rows)
        int n = a.Rows;
        int m = b.Cols;
        Matrix result = new Matrix(n,m);
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < m; j++)
            {
                double sum = 0.0;
                for (int k = 0; k < inner; k++)
                    sum += a.data[i * inner + k] * b.data[k * m + j];  // row i of a * column j of b
                result.data[i * m + j] = sum;
            }
        }
        return result;
    }

    public Matrix Clone()
    {
        Matrix result = new Matrix(this.Rows, this.Cols);
        Array.Copy(this.data, result.data, this.data.Length);
        return result;
    }


    private static void RequireSameSize(Matrix a , Matrix b , string op)
    {
        if (a.Rows != b.Rows || a.Cols != b.Cols)
        {
             throw new ArgumentException(
            $"Operator {op} needs equal sizes, got {a.Rows}x{a.Cols} and {b.Rows}x{b.Cols}.");
        }
    }

    public Matrix Transpose()
    {
        var result = new Matrix(Cols, Rows);   // sizes swap
        for (int i = 0; i < Rows; i++)
            for (int j = 0; j < Cols; j++)
                result.data[j * Rows + i] = this.data[i * Cols + j];  
        return result;
    }

    public Matrix GetBlock(int row, int col, int rows, int cols)
    {
        if (row < 0 || row > this.Rows - rows)
            throw new ArgumentOutOfRangeException(nameof(row));
        if (col < 0 || col > this.Cols - cols)
            throw new ArgumentOutOfRangeException(nameof(col));

        Matrix result = new Matrix(rows, cols);
        for (int i = 0; i < rows; i++)
        {
            for (int j = 0; j < cols; j++)
            {
                result[i, j] = this[row + i, col + j];
            }
        }
        return result;
    }
    public void SetBlock(int row, int col, Matrix block)
    {
        ArgumentNullException.ThrowIfNull(block);
        if (row < 0 || row > this.Rows - block.Rows)
        throw new ArgumentOutOfRangeException(nameof(row));
        if (col < 0 || col > this.Cols - block.Cols)
        throw new ArgumentOutOfRangeException(nameof(col));
        for (int i = 0; i < block.Rows;i++)
        {
            for (int j = 0; j < block.Cols; j++)
            {
                this[i + row, j + col] = block[i, j];
            }
        }
    }

    

    public override string ToString()
    {
         StringBuilder sb = new StringBuilder();
        for (int i = 0; i < Rows; i++)
        {
            sb.Append('[');
            for (int j = 0; j < Cols; j++)
            {
                if (j > 0) sb.Append(' ');
                sb.Append(data[i * Cols + j].ToString("0.####"));
            }
            sb.Append(']');
            if (i < Rows - 1) sb.AppendLine();
        }
        return sb.ToString();
    }
}
