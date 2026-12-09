namespace TabuSearch;

public static class ObjectiveFunctions
{
    public static readonly string FunctionName = "f(x,y) = 0.2*(x^2+y^2)+5*sin(3*x)^2+5*sin(3*y)^2";
    public static readonly int Dimension = 2;
    public static double Demo(double[] point)
    {
        return 0.2d * (point[0] * point[0] + point[1] * point[1]) + 5d * Math.Pow(Math.Sin(3d * point[0]), 2) + 5d * Math.Pow(Math.Sin(3d * point[1]), 2d);
    }
}
