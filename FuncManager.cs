namespace TabuSearch;

public static class FuncManager
{
    //суда добавлять новые функции для меню
    public static readonly SortedDictionary<int, Function> Functions = new()
    {
        { 1, new YOZ() },
        { 2, new TEST() }
    };

    public static void PrintFuncMenu() 
    {
        foreach (var item in Functions)
        {
            Console.WriteLine($"{item.Key}: {item.Value.FunctionName}");
        }
    }

}

public class YOZ : Function
{
    public override string FunctionName { get; } = "f(x,y) = 0.2*(x^2+y^2)+5*sin(3*x)^2+5*sin(3*y)^2";
    public override int Dimension { get; } = 2;
    public override double Func(double[] point)
    {
        return 0.2d * (point[0] * point[0] + point[1] * point[1]) + 5d * Math.Pow(Math.Sin(3d * point[0]), 2) + 5d * Math.Pow(Math.Sin(3d * point[1]), 2d);
    }
}

public class TEST : Function
{
    public override string FunctionName { get; } = "f(x) = (x^2 - 4)^2 + x";
    public override int Dimension { get; } = 1;
    public override double Func(double[] point)
    {
        return Math.Pow(point[0] * point[0] - 4d, 2d) + point[0];
    }
}

public abstract class Function 
{
    public abstract string FunctionName { get; }
    public abstract int Dimension { get; }
    public abstract double Func(double[] point);
}
