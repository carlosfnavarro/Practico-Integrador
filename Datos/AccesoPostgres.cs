using Npgsql;
using System;

namespace PracticoIntegrador.Datos
{
    public class AccesoPostgresSql : IAccesoDatos
    {
        // Conexión maestra para crear la base de datos si no existe
        private const string MasterConn = "Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=postgres";
        // Conexión a la base de datos del práctico
        private const string AppConn = "Host=localhost;Port=5432;Database=practico;Username=postgres;Password=postgres";

        public void CrearEstructura()
        {
            Console.WriteLine("\n--- [PostgreSQL] RF2: Creando Estructura ---");
            
            // 1. Conexión al motor general para asegurar que la DB existe
            using (var connection = new NpgsqlConnection(MasterConn))
            {
                connection.Open();
                string checkDbQuery = "SELECT 1 FROM pg_database WHERE datname = 'practico';";
                bool dbExists = false;
                
                using (var command = new NpgsqlCommand(checkDbQuery, connection))
                {
                    using (var reader = command.ExecuteReader()) 
                    { 
                        dbExists = reader.HasRows; 
                    }
                }
                
                if (!dbExists)
                {
                    using (var command = new NpgsqlCommand("CREATE DATABASE practico;", connection)) 
                    { 
                        command.ExecuteNonQuery(); 
                        Console.WriteLine("[Postgres] Base de datos 'practico' creada con éxito.");
                    }
                }
            }

            // 2. Conexión a la DB del práctico para crear las tablas
            using (var connection = new NpgsqlConnection(AppConn))
            {
                connection.Open();
                
                // Limpieza de estructura previa respetando restricciones FK
                string dropTables = "DROP TABLE IF EXISTS detalle_pedido; DROP TABLE IF EXISTS pedidos; DROP TABLE IF EXISTS productos; DROP TABLE IF EXISTS clientes; DROP TABLE IF EXISTS categorias;";
                using (var command = new NpgsqlCommand(dropTables, connection)) 
                { 
                    command.ExecuteNonQuery(); 
                }

                // Definición DDL
                string createTables = @"
                    CREATE TABLE categorias (
                        id SERIAL PRIMARY KEY, 
                        nombre VARCHAR(100) NOT NULL
                    );
                    CREATE TABLE clientes (
                        id SERIAL PRIMARY KEY, 
                        nombre VARCHAR(100) NOT NULL, 
                        email VARCHAR(100) NOT NULL
                    );
                    CREATE TABLE productos (
                        id SERIAL PRIMARY KEY, 
                        nombre VARCHAR(100) NOT NULL, 
                        precio DECIMAL(10,2) NOT NULL, 
                        stock INT NOT NULL, 
                        categoria_id INT NOT NULL, 
                        FOREIGN KEY (categoria_id) REFERENCES categorias(id)
                    );
                    CREATE TABLE pedidos (
                        id SERIAL PRIMARY KEY, 
                        cliente_id INT NOT NULL, 
                        fecha TIMESTAMP NOT NULL, 
                        FOREIGN KEY (cliente_id) REFERENCES clientes(id)
                    );
                    CREATE TABLE detalle_pedido (
                        pedido_id INT NOT NULL, 
                        producto_id INT NOT NULL, 
                        cantidad INT NOT NULL, 
                        precio_unitario DECIMAL(10,2) NOT NULL, 
                        PRIMARY KEY (pedido_id, producto_id), 
                        FOREIGN KEY (pedido_id) REFERENCES pedidos(id), 
                        FOREIGN KEY (producto_id) REFERENCES productos(id)
                    );";
                    
                using (var command = new NpgsqlCommand(createTables, connection)) 
                { 
                    command.ExecuteNonQuery(); 
                }
            }
            Console.WriteLine("[Postgres] Estructura de tablas creada de manera limpia.");
        }

        public void InsertarDatosPrueba()
        {
            Console.WriteLine("\n--- [PostgreSQL] RF3: Insertando Datos de Prueba ---");
            using (var connection = new NpgsqlConnection(AppConn))
            {
                connection.Open();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        int catId, prodId1, prodId2, cliId, pedId;

                        // Insertar Categoría
                        using (var cmd = new NpgsqlCommand("INSERT INTO categorias (nombre) VALUES (@nombre) RETURNING id;", connection, transaction))
                        {
                            cmd.Parameters.AddWithValue("@nombre", "Electrónica");
                            catId = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        // Insertar Productos
                        using (var cmd = new NpgsqlCommand("INSERT INTO productos (nombre, precio, stock, categoria_id) VALUES (@n, @p, @s, @c) RETURNING id;", connection, transaction))
                        {
                            cmd.Parameters.AddWithValue("@n", "Notebook 14\""); 
                            cmd.Parameters.AddWithValue("@p", 850000.00); 
                            cmd.Parameters.AddWithValue("@s", 10); 
                            cmd.Parameters.AddWithValue("@c", catId);
                            prodId1 = Convert.ToInt32(cmd.ExecuteScalar());

                            cmd.Parameters.Clear();
                            cmd.Parameters.AddWithValue("@n", "Mouse inalámbrico"); 
                            cmd.Parameters.AddWithValue("@p", 12000.00); 
                            cmd.Parameters.AddWithValue("@s", 50); 
                            cmd.Parameters.AddWithValue("@c", catId);
                            prodId2 = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        // Insertar Cliente
                        using (var cmd = new NpgsqlCommand("INSERT INTO clientes (nombre, email) VALUES (@nombre, @email) RETURNING id;", connection, transaction))
                        {
                            cmd.Parameters.AddWithValue("@nombre", "Carlos Navarro"); 
                            cmd.Parameters.AddWithValue("@email", "carlos@mail.com");
                            cliId = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        // Insertar Pedido Cabecera
                        using (var cmd = new NpgsqlCommand("INSERT INTO pedidos (cliente_id, fecha) VALUES (@cli, @f) RETURNING id;", connection, transaction))
                        {
                            cmd.Parameters.AddWithValue("@cli", cliId); 
                            cmd.Parameters.AddWithValue("@f", DateTime.Now);
                            pedId = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        // Insertar Detalle de Pedidos
                        using (var cmd = new NpgsqlCommand("INSERT INTO detalle_pedido (pedido_id, producto_id, cantidad, precio_unitario) VALUES (@ped, @prod, @cant, @precio);", connection, transaction))
                        {
                            cmd.Parameters.AddWithValue("@ped", pedId); 
                            cmd.Parameters.AddWithValue("@prod", prodId1); 
                            cmd.Parameters.AddWithValue("@cant", 1); 
                            cmd.Parameters.AddWithValue("@precio", 850000.00);
                            cmd.ExecuteNonQuery();

                            cmd.Parameters.Clear();
                            cmd.Parameters.AddWithValue("@ped", pedId); 
                            cmd.Parameters.AddWithValue("@prod", prodId2); 
                            cmd.Parameters.AddWithValue("@cant", 2); 
                            cmd.Parameters.AddWithValue("@precio", 12000.00);
                            cmd.ExecuteNonQuery();
                        }

                        transaction.Commit();
                        Console.WriteLine("[Postgres] Todos los registros de prueba fueron insertados con transaccionalidad exitosa.");
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        Console.WriteLine("[Postgres ERROR] Falló la inserción inicial. Transacción revertida: " + ex.Message);
                        throw;
                    }
                }
            }
        }

        public void EjecutarOperaciones()
        {
            Console.WriteLine("\n--- [PostgreSQL] RF4: Ejecutando Consultas y Operaciones Atómicas ---");
            using (var connection = new NpgsqlConnection(AppConn))
            {
                connection.Open();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        // [C1] Consultar productos con su categoría
                        Console.WriteLine("\n[C1] Productos con su categoría:");
                        string qC1 = "SELECT p.id, p.nombre, p.precio, c.nombre AS cat FROM productos p INNER JOIN categorias c ON p.categoria_id = c.id ORDER BY p.id;";
                        using (var cmd = new NpgsqlCommand(qC1, connection, transaction))
                        using (var r = cmd.ExecuteReader())
                        {
                            while (r.Read()) 
                            {
                                Console.WriteLine($"   #{r["id"]} {r["nombre"]} - ${Convert.ToDecimal(r["precio"]):F2} [{r["cat"]}]");
                            }
                        }

                        // [C2] Detalle y total acumulado calculado del pedido #1
                        Console.WriteLine("\n[C2] Detalle y total del pedido #1:");
                        string qC2 = "SELECT p.nombre, dp.cantidad, dp.precio_unitario, (dp.cantidad * dp.precio_unitario) AS imp FROM detalle_pedido dp INNER JOIN productos p ON dp.producto_id = p.id WHERE dp.pedido_id = @id;";
                        decimal total = 0;
                        using (var cmd = new NpgsqlCommand(qC2, connection, transaction))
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

                        // [U1] Actualización masiva controlada mediante parámetros (+10%)
                        using (var cmd = new NpgsqlCommand("UPDATE productos SET precio = precio * @p WHERE categoria_id = @id;", connection, transaction))
                        {
                            cmd.Parameters.AddWithValue("@p", 1.10); 
                            cmd.Parameters.AddWithValue("@id", 1);
                            Console.WriteLine($"\n[U1] Incremento del 10% en categoría #1 realizado. Filas afectadas: {cmd.ExecuteNonQuery()}");
                        }

                        // [D1] Baja física controlada de un ítem del detalle
                        using (var cmd = new NpgsqlCommand("DELETE FROM detalle_pedido WHERE pedido_id = @pe AND producto_id = @pr;", connection, transaction))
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
                        Console.WriteLine("[Postgres ERROR] Error en operaciones del RF4. Cambios cancelados: " + ex.Message);
                        throw;
                    }
                }
            }
        }

        public void DemostrarRollback()
        {
            Console.WriteLine("\n--- [PostgreSQL] RF5: Demostración de Integridad con Rollback ---");
            using (var connection = new NpgsqlConnection(AppConn))
            {
                connection.Open();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        // 1. Inserción correcta
                        using (var cmd = new NpgsqlCommand("INSERT INTO categorias (nombre) VALUES ('Categoría Inestable');", connection, transaction)) 
                        { 
                            cmd.ExecuteNonQuery(); 
                        }
                        
                        // 2. Inserción incorrecta a propósito (Viola FK porque la categoría 9999 no existe)
                        using (var cmd = new NpgsqlCommand("INSERT INTO productos (nombre, precio, stock, categoria_id) VALUES ('Producto Inseguro', 500, 1, 9999);", connection, transaction)) 
                        { 
                            cmd.ExecuteNonQuery(); 
                        }
                        
                        transaction.Commit(); // No debería ejecutarse jamás
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        Console.WriteLine($"[OK] El Rollback funcionó a la perfección.");
                        Console.WriteLine($"[Postgres] Excepción capturada de forma controlada: {ex.Message}");
                    }
                }
            }
        }
    }
}