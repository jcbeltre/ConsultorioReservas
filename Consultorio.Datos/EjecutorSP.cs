using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace Consultorio.Datos
{
    /// <summary>
    /// Clase base de los repositorios. Ejecuta EXCLUSIVAMENTE procedimientos almacenados
    /// con parámetros tipados (SqlParameter) para prevenir SQL Injection.
    /// </summary>
    public abstract class EjecutorSP
    {
        private readonly IConexionFactory _factory;

        protected EjecutorSP(IConexionFactory factory)
        {
            _factory = factory;
        }

        protected List<T> ConsultarLista<T>(string sp, Func<SqlDataReader, T> mapear, params SqlParameter[] parametros)
        {
            var lista = new List<T>();
            Ejecutar(sp, parametros, cmd =>
            {
                using (var dr = cmd.ExecuteReader())
                    while (dr.Read()) lista.Add(mapear(dr));
            });
            return lista;
        }

        protected T ConsultarUno<T>(string sp, Func<SqlDataReader, T> mapear, params SqlParameter[] parametros) where T : class
        {
            T item = null;
            Ejecutar(sp, parametros, cmd =>
            {
                using (var dr = cmd.ExecuteReader())
                    if (dr.Read()) item = mapear(dr);
            });
            return item;
        }

        protected void EjecutarSinResultado(string sp, params SqlParameter[] parametros)
        {
            Ejecutar(sp, parametros, cmd => cmd.ExecuteNonQuery());
        }

        private void Ejecutar(string sp, SqlParameter[] parametros, Action<SqlCommand> accion)
        {
            try
            {
                using (var cn = _factory.CrearConexion())
                using (var cmd = new SqlCommand(sp, cn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    if (parametros != null) cmd.Parameters.AddRange(parametros);
                    cn.Open();
                    accion(cmd);
                }
            }
            catch (SqlException ex) when (ex.Number >= 50000)
            {
                // Error de negocio lanzado con THROW desde el procedimiento almacenado
                throw new DatosException(ex.Message, ex.Number, ex);
            }
            catch (SqlException ex)
            {
                throw new DatosException("Error de base de datos: " + ex.Message, ex.Number, ex);
            }
        }

        // ----------------- Ayudantes para crear parámetros tipados -----------------
        protected static SqlParameter P(string nombre, SqlDbType tipo, object valor, int tamano = 0)
        {
            var p = tamano > 0 ? new SqlParameter(nombre, tipo, tamano) : new SqlParameter(nombre, tipo);
            p.Value = valor ?? DBNull.Value;
            return p;
        }

        protected static SqlParameter Salida(string nombre, SqlDbType tipo)
        {
            return new SqlParameter(nombre, tipo) { Direction = ParameterDirection.Output };
        }

        protected static string Texto(SqlDataReader dr, string col)
        {
            var o = dr[col];
            return o == DBNull.Value ? null : Convert.ToString(o);
        }
    }
}
