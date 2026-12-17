# Print Configuration

Sends files to the printer through the Windows "print" verb. HandlerType `Print`. Windows only: each file is printed by its file type's default print handler on the default printer. Each file is reported once it has been handed to the print handler. When the print handler is a program that is already running, the report has no process id.

Linux and macOS have no print verb: there the file is started as a program, so a document (for example a `.txt` or `.pdf`) fails to start and the error is only logged, and an executable file is simply run.

## Commands

The Command does not choose a printer or an action; it is only copied into the activity report. Use any label, e.g. `print`.

## CommandArgs

Each entry is the full path of a file to print, handled in order. With an empty list the event does nothing. If one file fails, the remaining files of that event are skipped.

## HandlerArgs

None.

## Example

A sample timeline is also available in the [GHOSTS GitHub repository](<https://github.com/cmu-sei/GHOSTS/blob/master/src/Ghosts.Client.Universal/Sample%20Timelines/Print.json>).

```json
{
  "TimeLineHandlers": [
    {
      "HandlerType": "Print",
      "Initial": "",
      "UtcTimeOn": "00:00:00",
      "UtcTimeOff": "24:00:00",
      "Loop": false,
      "TimeLineEvents": [
        {
          "Command": "print",
          "CommandArgs": ["C:\\Temp\\print_test.txt"],
          "DelayBefore": 0,
          "DelayAfter": 900000
        }
      ]
    }
  ]
}
```

## Notes

- DelayBefore and DelayAfter are in milliseconds: a number, or `{"random": true, "min": 1000, "max": 5000}`. A string counts as 0.
- Each event also waits 1 second before printing, and 3 seconds after each file before closing the program that opened it.
