using Microsoft.Data.SqlClient;
using System;

namespace PracticoIntegrador.Datos
{
    public class AccesoSqlServer : IAccesoDatos
    {
        // Conexión maestra para validar si la base de datos existe
        private const string MasterConn = "Server=localhost,1433;Database=master;User Id=sa;Password=Curso.NET2026;TrustServerCertificate=True";
        // Conexión principal a la base de datos del práctico
        private const string AppConn = "Server=localhost,1433;Database=practico;User Id=sa;Password=Curso.NET2026;TrustServerCertificate=True";

        public void CrearEstructura()
        {
            Console.WriteLine("\n--- [SQL Server] RF2: Creando Estructura ---");
            
            // 1. Asegurar la existencia de la base de datos en 'master'
            using (var connection = new SqlConnection(MasterConn))
            {
                connection.Open();
                string checkDbQuery = "IF DB_ID('practico') IS NULL BEGIN CREATE DATABASE practico; END";
                using (var command = new SqlCommand(checkDbQuery, connection)) 
                { 
                    command.ExecuteNonQuery(); 
                    Console.WriteLine("[SQL Server] Base de datos 'practico' verificada/creada.");
                }
            }

            // 2. Conectarse a la base 'practico' para armar las tablas
            using (var connection = new SqlConnection(AppConn))
            {
                connection.Open();
                
                // Eliminar tablas previas en orden inverso por las restricciones de clave foránea
                string dropTables = @"
                    IF OBJECT_ID('detalle_pedido', 'U') IS NOT NULL DROP TABLE detalle_pedido;
                    IF OBJECT_ID('pedidos', 'U') IS NOT NULL DROP TABLE pedidos;
                    IF OBJECT_ID('productos', 'U') IS NOT NULL DROP TABLE productos;
                    IF OBJECT_ID('clientes', 'U') IS NOT NULL DROP TABLE clientes;
                    IF OBJECT_ID('categorias', 'U') IS NOT NULL DROP TABLE categorias;";
                    
                using (var command = new SqlCommand(dropTables, connection)) 
                { 
                    command.ExecuteNonQuery(); 
                }

                // Creación de las 5 tablas con sintaxis T-SQL
                string createTables = @"
                    CREATE TABLE categorias (
                        id INT IDENTITY(1,1) PRIMARY KEY, 
                        nombre VARCHAR(100) NOT NULL
                    );
                    CREATE TABLE clientes (
                        id INT IDENTITY(1,1) PRIMARY KEY, 
                        nombre VARCHAR(100) NOT NULL, 
                        email VARCHAR(100) NOT NULL
                    );
                    CREATE TABLE productos (
                        id INT IDENTITY(1,1) PRIMARY KEY, 
                        nombre VARCHAR(100) NOT NULL, 
                        precio DECIMAL(10,2) NOT NULL, 
                        stock INT NOT NULL, 
                        categoria_id INT NOT NULL FOREIGN KEY REFERENCES categorias(id)
                    );
                    CREATE TABLE pedidos (
                        id INT IDENTITY(1,1) PRIMARY KEY, 
                        cliente_id INT NOT NULL FOREIGN KEY REFERENCES clientes(id), 
                        fecha DATETIME NOT NULL
                    );
                    CREATE TABLE detalle_pedido (
                        pedido_id INT NOT NULL FOREIGN KEY REFERENCES pedidos(id), 
                        producto_id INT NOT NULL FOREIGN KEY REFERENCES productos(id), 
                        cantidad INT NOT NULL, 
                        precio_unitario DECIMAL(10,2) NOT NULL, 
                        PRIMARY KEY (pedido_id, producto_id)
                    );";
                    
                using (var command = new SqlCommand(createTables, connection)) 
                { 
                    command.ExecuteNonQuery(); 
                }
            }
            Console.WriteLine("[SQL Server] Tablas creadas de manera limpia.");
        }

        public void InsertarDatosPrueba()
        {
            Console.WriteLine("\n--- [SQL Server] RF3: Insertando Datos de Prueba ---");
            using (var connection = new SqlConnection(AppConn))
            {
                connection.Open();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        int catId, prodId1, prodId2, cliId, pedId;

                        // Insertar Categoría y capturar ID con SCOPE_IDENTITY()
                        using (var cmd = new SqlCommand("INSERT INTO categorias (nombre) VALUES (@nombre); SELECT SCOPE_IDENTITY();", connection, transaction))
                        {
                            cmd.Parameters.AddWithValue("@nombre", "Electrónica");
                            catId = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        // Insertar Productos (usamos el sufijo 'm' para indicar tipo decimal explícito en C#)
                        using (var cmd = new SqlCommand("INSERT INTO productos (nombre, precio, stock, categoria_id) VALUES (@n, @p, @s, @c); SELECT SCOPE_IDENTITY();", connection, transaction))
                        {
                            cmd.Parameters.AddWithValue("@n", "Notebook 14\""); 
                            cmd.Parameters.AddWithValue("@p", 850000.00m); 
                            cmd.Parameters.AddWithValue("@s", 10); 
                            cmd.Parameters.AddWithValue("@c", catId);
                            prodId1 = Convert.ToInt32(cmd.ExecuteScalar());

                            cmd.Parameters.Clear();
                            cmd.Parameters.AddWithValue("@n", "Mouse inalámbrico"); 
                            cmd.Parameters.AddWithValue("@p", 12000.00m); 
                            cmd.Parameters.AddWithValue("@s", 50); 
                            cmd.Parameters.AddWithValue("@c", catId);
                            prodId2 = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        // Insertar Cliente
                        using (var cmd = new SqlCommand("INSERT INTO clientes (nombre, email) VALUES (@nombre, @email); SELECT SCOPE_IDENTITY();", connection, transaction))
                        {
                            cmd.Parameters.AddWithValue("@nombre", "Carlos Navarro"); 
                            cmd.Parameters.AddWithValue("@email", "carlos@mail.com");
                            cliId = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        // Insertar Pedido Cabecera
                        using (var cmd = new SqlCommand("INSERT INTO pedidos (cliente_id, fecha) VALUES (@cli, @f); SELECT SCOPE_IDENTITY();", connection, transaction))
                        {
                            cmd.Parameters.AddWithValue("@cli", cliId); 
                            cmd.Parameters.AddWithValue("@f", DateTime.Now);
                            pedId = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        // Insertar Líneas de Detalle
                        using (var cmd = new SqlCommand("INSERT INTO detalle_pedido (pedido_id, producto_id, quantity = cantidad, precio_unitario) VALUES (@ped, @prod, @cant, @precio);", connection, transaction))
                        {
                            // Corrección de nombre de columna según enunciado de detalle_pedido: cantidad
                            string queryDetalle = "INSERT INTO detalle_pedido (pedido_id, producto_id, cantidad, precio_unitario) VALUES (@ped, @prod, @cant, @precio);";
                            cmd.CommandText = queryDetalle;

                            cmd.Parameters.AddWithValue("@ped", pedId); 
                            cmd.Parameters.AddWithValue("@prod", prodId1); 
                            cmd.Parameters.AddWithValue("@cant", 1); 
                            cmd.Parameters.AddWithValue("@precio", 850000.00m);
                            cmd.ExecuteNonQuery();

                            cmd.Parameters.Clear();
                            cmd.Parameters.AddWithValue("@ped", pedId); 
                            cmd.Parameters.AddWithValue("@prod", prodId2); 
                            cmd.Parameters.AddWithValue("@cant", 2); 
                            cmd.Parameters.AddWithValue("@precio", 12000.00m);
                            cmd.ExecuteNonQuery();
                        }

                        transaction.Commit();
                        Console.WriteLine("[SQL Server] Todos los registros de prueba fueron insertados con éxito.");
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        Console.WriteLine("[SQL Server ERROR] Falló la transacción de prueba: " + ex.Message);
                        throw;
                    }
                }
            }
        }

        public void EjecutarOperaciones()
        {
            Console.WriteLine("\n--- [SQL Server] RF4: Ejecutando Consultas y Operaciones Atómicas ---");
            using (var connection = new SqlConnection(AppConn))
            {
                connection.Open();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        // [C1] Productos con su categoría
                        Console.WriteLine("\n[C1] Productos con su categoría:");
                        string qC1 = "SELECT p.id, p.nombre, p.precio, c.nombre AS cat FROM productos p INNER JOIN categorias c ON p.categoria_id = c.id ORDER BY p.id;";
                        using (var cmd = new SqlCommand(qC1, connection, transaction))
                        using (var r = cmd.ExecuteReader())
                        {
                            while (r.Read()) 
                            {
                                Console.WriteLine($"   #{r["id"]} {r["nombre"]} - ${Convert.ToDecimal(r["precio"]):F2} [{r["cat"]}]");
                            }
                        }

                        // [C2] Detalle y total calculado del pedido #1
                        Console.WriteLine("\n[C2] Detalle y total del pedido #1:");
                        string qC2 = "SELECT p.nombre, dp.cantidad, dp.precio_unitario, (dp.cantidad * dp.precio_unitario) AS imp FROM detalle_pedido dp INNER JOIN productos p ON dp.producto_id = p.id WHERE dp.pedido_id = @id;";
                        decimal total = 0;
                        using (var cmd = new SqlCommand(qC2, connection, transaction))
                        {
                            cmd.Parameters.AddWithValue("@id", 1);
                            using (var r = cmd.ExecuteReader())
                            {
                                while (r.Read())
                                {
                                    total += Convert.ToDecimal(r["imp"]);
                                    Console.WriteLine($"   - {r["nombre"]} x{r["cantidad"]} @ ${Convert.ToDecimal(r["precio_unitario"]):F2} = ${Convert.ToDecimal(r["imp"]):F2}");
                                }
                            }
                        }
                        Console.WriteLine($"   >> TOTAL pedido #1: ${total:F2}");

                        // [U1] Actualización masiva con parámetros (+10% de precio)
                        using (var cmd = new SqlCommand("UPDATE productos SET precio = precio * @p WHERE categoria_id = @id;", connection, transaction))
                        {
                            cmd.Parameters.AddWithValue("@p", 1.10m); 
                            cmd.Parameters.AddWithValue("@id", 1);
                            Console.WriteLine($"\n[U1] Incremento del 10% en categoría #1 realizado. Filas afectadas: {cmd.ExecuteNonQuery()}");
                        }

                        // [D1] Baja física de una línea del detalle
                        using (var cmd = new SqlCommand("DELETE FROM detalle_pedido WHERE pedido_id = @pe AND producto_id = @pr;", connection, transaction))
                        {
                            cmd.Parameters.AddWithValue("@pe", 1); 
                            cmd.Parameters.AddWithValue("@pr", 2);
                            Console.WriteLine($"[D1] Registro eliminado en detalle_pedido (Pedido 1, Producto 2). Filas afectadas: {cmd.ExecuteNonQuery()}");
                        }

                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        Console.WriteLine("[SQL Server ERROR] Fallaron las operaciones atómicas: " + ex.Message);
                        throw;
                    }
                }
            }
        }

        public void DemostrarRollback()
        {
            Console.WriteLine("\n--- [SQL Server] RF5: Demostración de Integridad con Rollback ---");
            using (var connection = new SqlConnection(AppConn))
            {
                connection.Open();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        // 1. Registro correcto transitorio
                        using (var cmd = new SqlCommand("INSERT INTO categorias (nombre) VALUES ('Categoría Inestable');", connection, transaction)) 
                        { 
                            cmd.ExecuteNonQuery(); 
                        }
                            // 2. Registro incorrecto para forzar error (FK fallida)
                        using (var cmd = new SqlCommand("INSERT INTO productos (nombre, precio, stock, categoria_id) VALUES ('Producto Inseguro', 500, 1, 9999);", connection, transaction)) 
                        { 
                            cmd.ExecuteNonQuery(); 
                        }
                        
                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        Console.WriteLine($"[OK] El Rollback de SQL Server funcionó a la perfección.");
                        Console.WriteLine($"[SQL Server] Excepción capturada con éxito: {ex.Message}");
                    }
                }
            }
        }
    }
}