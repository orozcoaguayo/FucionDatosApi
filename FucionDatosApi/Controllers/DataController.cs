using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using FucionDatosApi.Models;
using System.Threading.Tasks;

namespace FucionDatosApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DataController : ControllerBase
    {
        private readonly string _connectionString;

        public DataController(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var items = new List<DataItem>();

            try
            {
                await using var conn = new SqlConnection(_connectionString);
                await using var cmd = conn.CreateCommand();

                cmd.CommandText = "SELECT Id, Name, Category, Value FROM DataItems";
                cmd.CommandType = CommandType.Text;

                await conn.OpenAsync();

                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    items.Add(new DataItem
                    {
                        Id = reader.GetInt32(reader.GetOrdinal("Id")),
                        Name = reader.GetString(reader.GetOrdinal("Name")),
                        Category = reader.IsDBNull(reader.GetOrdinal("Category")) ? null : reader.GetString(reader.GetOrdinal("Category")),
                        Value = reader.GetDouble(reader.GetOrdinal("Value"))
                    });
                }

                return Ok(items);
            }
            catch (SqlException ex)
            {
                return StatusCode(500, new { error = "Database error", detail = ex.Message });
            }
            catch (System.Exception ex)
            {
                return StatusCode(500, new { error = "Unexpected error", detail = ex.Message });
            }
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            try
            {
                await using var conn = new SqlConnection(_connectionString);
                await using var cmd = conn.CreateCommand();

                cmd.CommandText = "SELECT Id, Name, Category, Value FROM DataItems WHERE Id = @Id";
                cmd.Parameters.Add(new SqlParameter("@Id", SqlDbType.Int) { Value = id });

                await conn.OpenAsync();

                await using var reader = await cmd.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                {
                    return NotFound(new { message = "DataItem not found" });
                }

                var item = new DataItem
                {
                    Id = reader.GetInt32(reader.GetOrdinal("Id")),
                    Name = reader.GetString(reader.GetOrdinal("Name")),
                    Category = reader.IsDBNull(reader.GetOrdinal("Category")) ? null : reader.GetString(reader.GetOrdinal("Category")),
                    Value = reader.GetDouble(reader.GetOrdinal("Value"))
                };

                return Ok(item);
            }
            catch (SqlException ex)
            {
                return StatusCode(500, new { error = "Database error", detail = ex.Message });
            }
            catch (System.Exception ex)
            {
                return StatusCode(500, new { error = "Unexpected error", detail = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] DataItem input)
        {
            if (input == null)
                return BadRequest(new { message = "Input is null" });

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                // Check duplicate Id (if client supplied an Id)
                if (input.Id > 0)
                {
                    await using var checkConn = new SqlConnection(_connectionString);
                    await using var checkCmd = checkConn.CreateCommand();
                    checkCmd.CommandText = "SELECT COUNT(1) FROM DataItems WHERE Id = @Id";
                    checkCmd.Parameters.Add(new SqlParameter("@Id", SqlDbType.Int) { Value = input.Id });
                    await checkConn.OpenAsync();
                    var exists = (int)await checkCmd.ExecuteScalarAsync() > 0;
                    if (exists)
                        return Conflict(new { message = "A DataItem with the provided Id already exists" });
                }

                await using var conn = new SqlConnection(_connectionString);
                await using var cmd = conn.CreateCommand();

                cmd.CommandText = "INSERT INTO DataItems (Name, Category, Value) OUTPUT INSERTED.Id VALUES (@Name, @Category, @Value)";
                cmd.Parameters.Add(new SqlParameter("@Name", SqlDbType.NVarChar, 200) { Value = (object)input.Name ?? DBNull.Value });
                cmd.Parameters.Add(new SqlParameter("@Category", SqlDbType.NVarChar, 200) { Value = (object)input.Category ?? DBNull.Value });
                cmd.Parameters.Add(new SqlParameter("@Value", SqlDbType.Float) { Value = input.Value });

                await conn.OpenAsync();

                var newIdObj = await cmd.ExecuteScalarAsync();
                if (newIdObj == null)
                    return StatusCode(500, new { message = "Failed to insert item" });

                input.Id = Convert.ToInt32(newIdObj);

                return CreatedAtAction(nameof(GetById), new { id = input.Id }, input);
            }
            catch (SqlException ex)
            {
                return StatusCode(500, new { error = "Database error", detail = ex.Message });
            }
            catch (System.Exception ex)
            {
                return StatusCode(500, new { error = "Unexpected error", detail = ex.Message });
            }
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] DataItem input)
        {
            if (input == null)
                return BadRequest(new { message = "Input is null" });

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (id <= 0)
                return BadRequest(new { message = "Invalid id" });

            try
            {
                await using var conn = new SqlConnection(_connectionString);
                await using var cmd = conn.CreateCommand();

                cmd.CommandText = "UPDATE DataItems SET Name = @Name, Category = @Category, Value = @Value WHERE Id = @Id";
                cmd.Parameters.Add(new SqlParameter("@Name", SqlDbType.NVarChar, 200) { Value = (object)input.Name ?? DBNull.Value });
                cmd.Parameters.Add(new SqlParameter("@Category", SqlDbType.NVarChar, 200) { Value = (object)input.Category ?? DBNull.Value });
                cmd.Parameters.Add(new SqlParameter("@Value", SqlDbType.Float) { Value = input.Value });
                cmd.Parameters.Add(new SqlParameter("@Id", SqlDbType.Int) { Value = id });

                await conn.OpenAsync();

                var rows = await cmd.ExecuteNonQueryAsync();
                if (rows == 0)
                    return NotFound(new { message = "DataItem not found" });

                input.Id = id;
                return Ok(input);
            }
            catch (SqlException ex)
            {
                return StatusCode(500, new { error = "Database error", detail = ex.Message });
            }
            catch (System.Exception ex)
            {
                return StatusCode(500, new { error = "Unexpected error", detail = ex.Message });
            }
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                await using var conn = new SqlConnection(_connectionString);
                await using var cmd = conn.CreateCommand();

                cmd.CommandText = "DELETE FROM DataItems WHERE Id = @Id";
                cmd.Parameters.Add(new SqlParameter("@Id", SqlDbType.Int) { Value = id });

                await conn.OpenAsync();

                var rows = await cmd.ExecuteNonQueryAsync();
                if (rows == 0)
                    return NotFound(new { message = "DataItem not found" });

                return NoContent();
            }
            catch (SqlException ex)
            {
                return StatusCode(500, new { error = "Database error", detail = ex.Message });
            }
            catch (System.Exception ex)
            {
                return StatusCode(500, new { error = "Unexpected error", detail = ex.Message });
            }
        }
    }
}
