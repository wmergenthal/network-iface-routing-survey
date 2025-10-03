// Console program to list network interfaces and their relevant attributes
//
// W. Mergenthal, SIL
//
// 03 Oct 2025: copy from show_network_interfaces_06.cs, upload to GitHub
//
// dev tool: Microsoft (R) Visual C# Compiler version 4.14.0-3.25412.6 (c167adef)
// to build: launch the Visual Studio 2022 "Command Prompt, VS 2022" then, from
//           within that console, execute the following line:
//           csc.exe network-iface-routing-survey.cs /t:exe /out:network-iface-routing-survey.exe
// to run  : network-iface-routing-survey.exe

using System;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Collections.Generic;
using System.Runtime.InteropServices;  // for 'iphlpapi.dll'

class Program
{
    // Console app: globals must be static for member functions to have access
    static List<NetworkInterface> ActiveInterfacesWiFi = new List<NetworkInterface>();
    static List<NetworkInterface> ActiveInterfacesWired = new List<NetworkInterface>();

    // Layout of a row in the IPv4 routing table.
    [StructLayout(LayoutKind.Sequential)]
    public struct MIB_IPFORWARDROW
    {
        public uint dwForwardDest;
        public uint dwForwardMask;
        public uint dwForwardPolicy;
        public uint dwForwardNextHop;
        public int dwForwardIfIndex;
        public int dwForwardType;
        public int dwForwardProto;
        public int dwForwardAge;
        public int dwForwardNextHopAS;
        public int dwForwardMetric1;  // the "interface metric" we need
        public int dwForwardMetric2;
        public int dwForwardMetric3;
        public int dwForwardMetric4;
        public int dwForwardMetric5;
    }

    // Holds a copy of the IPv4 routing table, which we will examine
    // to find which row/route has the lowest "interface metric".
    [StructLayout(LayoutKind.Sequential)]
    private struct MIB_IPFORWARDTABLE
    {
        private int dwNumEntries;
        private MIB_IPFORWARDROW table;
    }

    // We use an unmanaged function in the C/C++ DLL "iphlpapi.dll".
    //   - "true": calling this function *can* set an error code,
    //     which will be retrieveable via Marshal.GetLastWin32Error()
    [DllImport("iphlpapi.dll", SetLastError = true)]
    static extern int GetIpForwardTable(IntPtr pIpForwardTable, ref int pdwSize, bool bOrder);

    // -------------------------------------------------------------------------
    static void Main(string[] args)
    {
        Program.checkNetworkInterfaces();
        Program.dumpActiveInterfaces();

        // Show current time and/or date. This can be helpful in cases where,
        // for example, we want to see how long it takes for the network stack
        // to bring up or take down an interface.
        // Adjusting the format can make it sparse or quite full, as desired.

        DateTime currentDateTime = DateTime.Now;
        //string formattedDateTime = currentDateTime.ToString("dddd, dd MMMM yyyy HH:mm:ss");
        //string formattedDateTime = currentDateTime.ToString("hh:mm:ss tt");
        string formattedDateTime = currentDateTime.ToString("hh:mm:ss tt, dd MMMM yyyy");
        Console.WriteLine("\n>>> " + formattedDateTime);
    }

    // -------------------------------------------------------------------------
    // Check all network interfaces, and note (in lists) which ones are IPv4 and
    // are active.
    // For debug we also print to the console several attributes of interest.
    //
    private static void checkNetworkInterfaces()
    {
        int i = -1;  // incr'd before first use due to where it is in the loop
        int j = 0;
        int k = 0;

        Console.WriteLine("Check all network interfaces, begin:");

        foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            Console.WriteLine("  ----------");
            i++;  // do it here so an increment still happens after a 'continue'
            Console.WriteLine("  nic[" + i + "].Name = " + nic.Name);
            Console.WriteLine("  nic[" + i + "].Id   = " + nic.Id);
            Console.WriteLine("  nic[" + i + "].Description = " + nic.Description);
            Console.WriteLine("  nic[" + i + "].NetworkInterfaceType = " + nic.NetworkInterfaceType);
            Console.WriteLine("  nic[" + i + "].OperationalStatus = " + nic.OperationalStatus);
            Console.WriteLine("  nic[" + i + "].Speed = " + nic.Speed);
            //Console.WriteLine("  nic[" + i + "], MAC = " + nic.GetPhysicalAddress());

            if (!nic.Supports(NetworkInterfaceComponent.IPv6))
            {
                Console.WriteLine("    - does not support IPv6 -"); // on my machine only Wi-Fi has this
            }
            if (!nic.Supports(NetworkInterfaceComponent.IPv4))
            {
                Console.WriteLine("    - does not support IPv4 -");
                continue;
            }

            IPInterfaceProperties ipProps = nic.GetIPProperties();
            if (ipProps == null)
            {
                Console.WriteLine("    - IP information not available -");
                continue;
            }
            IPv4InterfaceProperties ipPropsV4 = ipProps.GetIPv4Properties();
            if (ipPropsV4 == null)
            {
                Console.WriteLine("    - IPv4 information not available -");
                continue;
            }

            Console.WriteLine("  nic[" + i + "], ipPropsV4.Index = " + ipPropsV4.Index);

            // Getting this far means this network interface supports IPv4. It
            // can thus be considered a candidate interface if it is also active.
            // Save candidates in the appropriate (wired or wireless) list.
            if (nic.OperationalStatus == OperationalStatus.Up)
            {
                if (nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211)
                {
                    // Wi-Fi candidate: record it and note its metric.
                    Console.WriteLine("  nic[" + i + "], Metric = " + getMetricForInterface(ipPropsV4.Index));
                    ActiveInterfacesWiFi.Add(nic);
                    Console.WriteLine("    >>> added to list ActiveInterfacesWiFi[" + j + "]");
                    j++;
                }
                else if (nic.NetworkInterfaceType == NetworkInterfaceType.Ethernet)
                {
                    // Ethernet candidate: record it and note its metric.
                    Console.WriteLine("  nic[" + i + "], Metric = " + getMetricForInterface(ipPropsV4.Index));
                    ActiveInterfacesWired.Add(nic);
                    Console.WriteLine("    >>> added to list ActiveInterfacesWired[" + k + "]");
                    k++;
                }
            }

            // Show all IP addresses held by this network interface. Also show
            // all IPv4 netmasks. Note that IPv4 netmasks contain all zeroes for
            // IPv6 addresses (which we don't use).
            //foreach (UnicastIPAddressInformation ip in ipProps.UnicastAddresses)
            //{
            //    Console.WriteLine("  nic[" + i + "], ipProps.ip.Address  = " + ip.Address.ToString());
            //    Console.WriteLine("  nic[" + i + "], ipProps.ip.IPv4Mask = " + ip.IPv4Mask);
            //}

            // Show IPv4 addresses and netmasks held by this network interface (but
            // we expect only one). There might be one or more IPv6 addresses but we
            // don't care about those.
            foreach (UnicastIPAddressInformation ip in ipProps.UnicastAddresses)
            {
                // filter for IPv4 (IPv6 filter would be 'InterNetworkV6')
                if (ip.Address.AddressFamily == AddressFamily.InterNetwork)
                {
                    Console.WriteLine("  nic[" + i + "], IPv4 address = " + ip.Address);
                    Console.WriteLine("  nic[" + i + "], IPv4 netmask = " + ip.IPv4Mask);
                }
            }
        }
        Console.WriteLine("\nAll {0} network interfaces checked. {1} are active.", ++i, j+k);
        Console.WriteLine("Network stack will use the interface with the lowest Metric.");
    }

    // -------------------------------------------------------------------------
    // Print to console what got recorded in the active interface lists.
    //
    private static void dumpActiveInterfaces()
    {
        Console.WriteLine("\n>>> {0} Active interfaces, Wireless80211:", ActiveInterfacesWiFi.Count);
        foreach (NetworkInterface nic in ActiveInterfacesWiFi)
        {
            // Don't need to check for IP & IPv4 support (was checked before
            // adding this interface into the active list). Just use it.
            IPInterfaceProperties ipProps = nic.GetIPProperties();
            IPv4InterfaceProperties ipPropsV4 = ipProps.GetIPv4Properties();
            Console.WriteLine("  ----------");
            Console.WriteLine("  Name   = " + nic.Name);
            Console.WriteLine("  Metric = " + getMetricForInterface(ipPropsV4.Index));
        }
        Console.WriteLine("  ----------");

        Console.WriteLine("\n>>> {0} Active interfaces, Ethernet:", ActiveInterfacesWired.Count);
        foreach (NetworkInterface nic in ActiveInterfacesWired)
        {
            // Don't need to check for IP & IPv4 support (was checked before
            // adding this interface into the active list). Just use it.
            IPInterfaceProperties ipProps = nic.GetIPProperties();
            IPv4InterfaceProperties ipPropsV4 = ipProps.GetIPv4Properties();
            Console.WriteLine("  ----------");
            Console.WriteLine("  Name   = " + nic.Name);
            Console.WriteLine("  Metric = " + getMetricForInterface(ipPropsV4.Index));
        }
        Console.WriteLine("  ----------");
    }

    // -------------------------------------------------------------------------
    // Get a key piece of info ("metric") from the specified network interface.
    // https://learn.microsoft.com/en-us/windows/win32/api/iphlpapi/nf-iphlpapi-getipforwardtable
    //
    // Retrieving the metric is not as simple as grabbing one of the fields in
    // the network interface. The metric resides in the network stack routing
    // table. One of the interface fields ("Index") is also in the routing table
    // and is how we correlate the two.
    //   - Calling code (walking the interface collection) passes in the index
    //     of the interface whose "best" metric it wants.
    //   - This function walks the routing table looking for all rows (each of
    //     which is a route) containing that index. It notes the metric in each
    //     route and returns the lowest among all routes/rows for the interface.
    //
    private static int getMetricForInterface(int interfaceIndex)
    {
        // Initialize to "worst" possible metric (Win10 Pro: 2^31 - 1).
        // It can only get better from there!
        int bestMetric = int.MaxValue;

        // Preliminary: call with a null buffer ('size') to learn how large a
        // buffer is needed to hold a copy of the routing table.
        int size = 0;
        GetIpForwardTable(IntPtr.Zero, ref size, false);

        IntPtr tableBuf;

        try
        {
            // 'size' now shows how large a buffer is needed, so allocate it.
            tableBuf = Marshal.AllocHGlobal(size);
        }
        catch (OutOfMemoryException e)
        {
            Console.WriteLine("  GetMetricForInterface, ERROR creating table: " + e);
            return bestMetric;
        }

        try
        {
            // Copy the routing table into buffer for examination.
            // If the result code is not 0 then something went wrong.
            int error = GetIpForwardTable(tableBuf, ref size, false);
            if (error != 0)
            {
                // It is tempting to add a dealloc call here before bailing, but
                // don't. The dealloc in the finally-block *will* be done (I checked).
                Console.WriteLine("  GetMetricForInterface, ERROR, GetIpForwardTable() = {0}, returning {1}", error, bestMetric);
                return bestMetric;
            }

            // Get number of routing table entries.
            int numEntries = Marshal.ReadInt32(tableBuf);

            // Advance pointer past the integer to point at 1st row.
            IntPtr rowPtr = IntPtr.Add(tableBuf, 4);

            // Walk the routing table looking for rows involving the the network
            // interface passed in. For each such row/route, check the metric.
            // If it is lower than the lowest we've yet seen, save it to become
            // the new benchmark.
            for (int i = 0; i < numEntries; i++)
            {
                MIB_IPFORWARDROW row = Marshal.PtrToStructure<MIB_IPFORWARDROW>(rowPtr);
                if (row.dwForwardIfIndex == interfaceIndex)
                {
                    bestMetric = Math.Min(bestMetric, row.dwForwardMetric1);
                }
                rowPtr = IntPtr.Add(rowPtr, Marshal.SizeOf<MIB_IPFORWARDROW>());
            }
        }
        catch (Exception e)
        {
            if (e is AccessViolationException || e is MissingMethodException)
            {
                Console.WriteLine("  GetMetricForInterface, ERROR: " + e);
            }
        }
        finally
        {
            Marshal.FreeHGlobal(tableBuf);
        }

        return bestMetric;
    }
}
