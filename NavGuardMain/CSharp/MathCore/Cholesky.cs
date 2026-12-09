
namespace NavGuard.CSharp.MathCore;

public static class Cholesky
{
    public static Matrix Decompose(Matrix A)
    {
        if (A.Rows != A.Cols)
            throw new ArgumentException("Matrix must be square.");
        if (!A.ApproxEquals(A.Transpose()))
            throw new ArgumentException("Matrix must be symmetric.");
        Matrix L = new Matrix (A.Rows,A.Cols);

        for (int i = 0; i < A.Rows; i++)
        {
            for (int j = 0; j <= i; j++)            // only the lower half, diagonal included
            {
                double sum = 0.0;
                for (int k = 0; k < j; k++)
                    sum += L[i, k] * L[j, k];

                if (i == j)
                {
                    double diag = A[i, i] - sum;
                    if (diag <= 0.0)
                        throw new InvalidOperationException(
                            $"Matrix is not positive definite (row {i}: {diag}).");
                    L[i, i] = Math.Sqrt(diag);
                }
                else
                {
                    L[i, j] = (A[i, j] - sum) / L[j, j];
                }
            }
        }
        return L;
    }

    public static Matrix ForwardSubstitution(Matrix L, Matrix b) // b is a matrix incase we want to run multiple problems on the same "A" matrix.
    {
        ArgumentNullException.ThrowIfNull(L);
        ArgumentNullException.ThrowIfNull(b);
        int n = L.Rows;
        if (L.Cols != n)
            throw new ArgumentException("L must be square.");
        if (b.Rows != n)
            throw new ArgumentException("b must have the same number of rows as L.");

        Matrix y = new Matrix(n, b.Cols);
        for (int c = 0; c < b.Cols; c++)          // each colum of b is a seperate problem 
        {
            for (int i = 0; i < n; i++)           
            {
                double sum = 0.0;
                for (int k = 0; k < i; k++)       // only left of the diagonal
                    sum += L[i, k] * y[k, c];
                y[i, c] = (b[i, c] - sum) / L[i, i];
            }
        }
        return y;
    }
    public static Matrix BackSubstitution(Matrix L, Matrix y)
    {
        ArgumentNullException.ThrowIfNull(L);
        ArgumentNullException.ThrowIfNull(y);
        int n = L.Rows;
        if (L.Cols != n)
            throw new ArgumentException("L must be square.");
        if (y.Rows != n)
            throw new ArgumentException("y must have the same number of rows as L.");

        Matrix x = new Matrix(n, y.Cols);
        for (int c = 0; c < y.Cols; c++)
        {
            for (int i = n - 1; i >= 0; i--)      
            {
                double sum = 0.0;
                for (int k = i + 1; k < n; k++)   
                    sum += L[k, i] * x[k, c];     
                x[i, c] = (y[i, c] - sum) / L[i, i];
            }
        }
        return x;
    }
    public static Matrix Solve(Matrix A, Matrix b)
    {
        Matrix L = Decompose(A);
        Matrix y = ForwardSubstitution(L,b);
        return BackSubstitution(L,y);
    }


    
}