using System;
using System.ComponentModel.DataAnnotations;

namespace FucionDatosApi.Models
{
    public class DataItem
    {
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        public string Name { get; set; }

        [StringLength(200)]
        public string? Category { get; set; }

        [Range(0.0000001, double.MaxValue, ErrorMessage = "Value must be greater than 0")]
        public double Value { get; set; }
    }
}
