// WARNING: Do not modify! Generated file.

namespace UnityEngine.Purchasing.Security {
    public class GooglePlayTangle
    {
        private static byte[] data = System.Convert.FromBase64String("HF4A8Vhm2HtnIoNiwm7NEiCa8K2vwBiJ1oD6wq+UmPEqSpZrreSgOa0GJ6nKDLH8Fb4zK+LP6dmvCDF7y9MSUT9uisT1e4UYFDFtQ7zLjFQCxXoOK88uE94NH4JxmPeKoa3JOLobuMk22UGOYEbxIRWP7GiHSLn/lXyztTL3Hjwg5NzVPCL2t2tEfEvkVtX25NnS3f5SnFIj2dXV1dHU1zZFemXFH1s6Gh0OYZruY9/Ap2aIVDkgEDNHdlIrEIgpuQ4wbCUZdTrIB4NbZXdXOwtTeUpk1aJoFFhIbFbV29TkVtXe1lbV1dRmFgVdV+YreTUDxT6WGKBKYdjSiXSb9joEffuMbgwlf3seZH3+vQHSdpdaUQpch9JepAjFqdoMOdbX1dTV");
        private static int[] order = new int[] { 3,7,10,11,8,8,6,11,12,13,10,11,13,13,14 };
        private static int key = 212;

        public static readonly bool IsPopulated = true;

        public static byte[] Data() {
        	if (IsPopulated == false)
        		return null;
            return Obfuscator.DeObfuscate(data, order, key);
        }
    }
}
