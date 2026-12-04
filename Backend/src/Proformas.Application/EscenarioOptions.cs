namespace Proformas.Application;

public sealed class EscenarioOptions
{
    public PermisosOptions Permisos { get; set; } = new();
    public ParametrosOptions Parametros { get; set; } = new();
}

public sealed class PermisosOptions
{
    public int[] Activos { get; set; } = [];
}

public sealed class ParametrosOptions
{
    public string Par_Emp_PAIS { get; set; } = "";
    public string VPAR_impu1SR { get; set; } = "";
    public int VPAR_cantdecimal { get; set; }
    public int VPAR_decimalPRE { get; set; }
    public string ForDECIMALpre { get; set; } = "";
    public string VPAR_tipoprecio { get; set; } = "";
    public string VPAR_lista { get; set; } = "";
    public string VPAR_concre { get; set; } = "";
    public bool VPAR_Valida_Monto_CF { get; set; }
    public bool VPAR_NOnegativos { get; set; }
    public bool VPAR_existencia { get; set; }
    public string VPAR_costo { get; set; } = "";
}
