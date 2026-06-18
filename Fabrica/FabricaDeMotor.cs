using System; // Agregado para que reconozca ArgumentException
using PracticoIntegrador.Datos;
using PracticoIntegrador.Enumeradores;

namespace PracticoIntegrador.Fabrica
{
    public static class FabricaDeMotor
    {
        public static IAccesoDatos Crear(Motor motor)
        {
            switch (motor)
            {
                case Motor.PostgreSql:
                    // CORREGIDO: Se quitó la 's' extra (de PostgresSql a PostgreSql)
                    return new AccesoPostgresSql();
                
                case Motor.SqlServer:
                    return new AccesoSqlServer();
                
                case Motor.MySql:
                    return new AccesoMySql();
                
                default:
                    throw new ArgumentException("Motor de base de datos no soportado.");
            }
        }
    }
}