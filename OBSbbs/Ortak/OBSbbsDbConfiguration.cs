using System;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Data.Entity.SqlServer;

namespace OBSbbs.Ortak
{
    /// <summary>
    /// EF6 yapılandırma sınıfı. Thread bazlı askıya alma bayrağı ile
    /// transaction içindeki işlemlerin NotSupportedException fırlatmasını engeller.
    /// </summary>
    public class OBSbbsDbConfiguration : DbConfiguration
    {
        [ThreadStatic]
        public static bool RetryAskidaMi;

        public OBSbbsDbConfiguration()
        {
            SetExecutionStrategy(
                "System.Data.SqlClient",
                () => RetryAskidaMi
                        ? (IDbExecutionStrategy)new DefaultExecutionStrategy()
                        : new OBSbbsRetryStrategy());
        }
    }
}