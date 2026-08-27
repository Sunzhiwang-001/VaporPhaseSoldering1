# VaporPhaseSoldering

WPF upper-computer framework for a vapor phase soldering machine.

Current confirmed facts:

- PLC family: Inovance Easy523.
- Application type: WPF .NET 10 Windows upper-computer/HMI.

Pending facts:

- PLC point table.
- Final Modbus parameters.
- Temperature zone count.
- Process segment rules.
- Pogo Pin connection form.
- Safety interlock point list.

Safety principle:

- Emergency stop and machine interlocks must be implemented by PLC hardware logic first.
- The upper computer monitors states and sends controlled commands only.
