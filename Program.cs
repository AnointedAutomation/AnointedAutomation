using System;
using System.Net.Http;
using System.Threading;

class Program
{
    static void M(CancellationToken ct)
    {
        try
        {
            throw new Exception("x");
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ExceptionPolicy.CanRecover(ex))
        {
            Console.WriteLine(ex.Message);
        }
    }
}
static class ExceptionPolicy { public static bool CanRecover(Exception ex) => true; }
