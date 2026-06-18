using System;
using PracticoIntegrador.Datos;
using PracticoIntegrador.Enumeradores;
using PracticoIntegrador.Fabrica;

namespace PracticoIntegrador
{
    internal class Program
    {
        static void Main(string[] args)
        {
            // Forzar que la consola de Windows 11 muestre correctamente los signos de pesos ($) y tildes
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            
            bool salir = false;

            while (!salir)
            {
                Console.Clear();
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine("====================================================");
                Console.WriteLine("        PRÁCTICO INTEGRADOR — ADO.NET PURO          ");
                Console.WriteLine("====================================================");
                Console.ResetColor();
                Console.WriteLine("Seleccione el motor de base de datos para correr el flujo:\n");
                Console.WriteLine(" 1. PostgreSQL (Docker - Puerto 5432)");
                Console.WriteLine(" 2. SQL Server  (Docker - Puerto 1433)");
                Console.WriteLine(" 3. MySQL       (Docker - Puerto 3306)");
                Console.WriteLine(" 4. Salir del programa");
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine("====================================================");
                Console.ResetColor();
                Console.Write("Opción: ");

                string opcion = Console.ReadLine();
                Motor? motorSeleccionado = null;

                switch (opcion)
                {
                    case "1":
                        motorSeleccionado = Motor.PostgreSql;
                        break;
                    case "2":
                        motorSeleccionado = Motor.SqlServer;
                        break;
                    case "3":
                        motorSeleccionado = Motor.MySql;
                        break;
                    case "4":
                        salir = true;
                        Console.WriteLine("\n¡Programa finalizado con éxito!");
                        continue;
                    default:
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.WriteLine("\n[Error] Opción inválida. Presione una tecla para reintentar...");
                        Console.ResetColor();
                        Console.ReadKey();
                        continue;
                }

                if (motorSeleccionado.HasValue)
                {
                    EjecutarFlujoDeBaseDeDatos(motorSeleccionado.Value);
                }
            }
        }

        private static void EjecutarFlujoDeBaseDeDatos(Motor motor)
        {
            Console.Clear();
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"====================================================");
            Console.WriteLine($" EJECUTANDO FLUJO COMPLETO EN MOTOR: {motor.ToString().ToUpper()} ");
            Console.WriteLine($"====================================================\n");
            Console.ResetColor();

            try
            {
                // 1. Uso del patrón Factory para obtener la estrategia correcta de manera desacoplada
                IAccesoDatos servicioDatos = FabricaDeMotor.Crear(motor);

                // 2. Ejecución secuencial de los requerimientos funcionales (RF) de la consigna
                servicioDatos.CrearEstructura();
                servicioDatos.InsertarDatosPrueba();
                servicioDatos.EjecutarOperaciones();
                servicioDatos.DemostrarRollback();

                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"\n====================================================");
                Console.WriteLine($" [ÉXITO] Flujo finalizado para {motor.ToString().ToUpper()}");
                Console.WriteLine($"====================================================");
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\n====================================================");
                Console.WriteLine($" [CRÍTICO] Ocurrió un error inesperado en el flujo:");
                Console.WriteLine($" {ex.Message}");
                Console.WriteLine($"====================================================");
            }
            finally
            {
                Console.ResetColor();
                Console.WriteLine("\nPresione cualquier tecla para regresar al menú principal...");
                Console.ReadKey();
            }
        }
    }
}