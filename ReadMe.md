This is a Windows console app to survey all network interfaces in a PC, and list them with many of their attributes.

The output is similar to what `ipconfig /all` returns. However, the focus here is on a subset of attributes I needed during 2025 dev work regarding the network interface that Windows chooses for an app to use. The network stack uses the “interface metric” property for this decision, and this app pulls that in from the routing table and reports it for active interfaces.

And, compared to ipconfig's format, the presentation of data from this app is easier on my eyes.

:-)

To build: the 1-line invocation is shown in a top-of-file comment. Or you can run the trivial batch file `build.bat`.

If you would rather not build, an executable binary is available here.