namespace SalesInvoice.Application.Helpers
{
    public static class CedulaHelper
    {
        public static bool IsValid(string cedula)
        {
            // 1. Validar que no sea nula y tenga 10 caracteres
            if (string.IsNullOrEmpty(cedula) || cedula.Length != 10)
            {
                return false;
            }

            // 2. Validar que solo contenga números
            if (!long.TryParse(cedula, out _))
            {
                return false;
            }

            // 3. Validar el código de provincia (dos primeros dígitos)
            if (!int.TryParse(cedula.Substring(0, 2), out int provincia))
            {
                return false;
            }

            if (provincia < 1 || (provincia > 24 && provincia != 30))
            {
                return false;
            }

            // 4. Validar el tercer dígito (debe ser menor a 6 para personas naturales)
            if (!int.TryParse(cedula.Substring(2, 1), out int tercerDigito))
            {
                return false;
            }

            if (tercerDigito >= 6)
            {
                return false;
            }

            // 5. Algoritmo de validación (Módulo 10)
            int total = 0;
            int[] coeficientes = { 2, 1, 2, 1, 2, 1, 2, 1, 2 };

            for (int i = 0; i < coeficientes.Length; i++)
            {
                int valor = int.Parse(cedula[i].ToString()) * coeficientes[i];
                total += (valor >= 10) ? valor - 9 : valor;
            }

            int digitoVerificadorCalculado = total % 10 == 0 ? 0 : 10 - (total % 10);
            int digitoVerificadorReal = int.Parse(cedula[9].ToString());

            return digitoVerificadorCalculado == digitoVerificadorReal;
        }
    }
}
