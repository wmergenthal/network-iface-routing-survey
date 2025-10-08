This is a Windows console app to survey all network interfaces in a PC, and list them with many of their attributes.

The output content is similar to what `ipconfig /all` returns. However, the focus here is on a subset of attributes I needed during 2025 dev work regarding the network interface that Windows chooses for an app to use. The network stack uses the “interface metric” property for this decision. This app pulls that in from the routing table and reports it for active Wi-Fi and Ethernet interfaces.

Following the report is a digest showing the active Wi-Fi and Ethernet interfaces that support IPv4. This digest includes the interface metrics so one can see at a glance which interface the stack will use.

To build: the 1-line invocation is shown in a top-of-file comment. Or you can run the trivial batch file `build.bat`.

If you would rather not build, an executable binary is available here.