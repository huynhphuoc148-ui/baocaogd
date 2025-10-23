namespace GDbaocao.Models
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;
    using System.ComponentModel.DataAnnotations.Schema;
    using System.Data.Entity.Spatial;

    [Table("ChiTieu")]
    public partial class ChiTieu
    {
        [Key]
        public int MaChi { get; set; }

        public int? MaLoai { get; set; }

        public decimal? SoTien { get; set; }

        [Column(TypeName = "date")]
        public DateTime? NgayChi { get; set; }

        [StringLength(200)]
        public string MoTa { get; set; }

        public virtual LoaiChiTieu LoaiChiTieu { get; set; }
    }
}
