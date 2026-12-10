# Print Configuration

Sends files to the printer through the Windows shell "print" verb. HandlerType `Print`. Intended for Windows: each file is printed by its file type's registered print handler to the default printer. On other operating systems the verb is ignored and the file is only opened. A file type without a print handler fails; the error is only logged and nothing is reported.

## Commands

The Command does not choose a printer or an action; it is only copied into the activity report. Use any label, e.g. `print`.

## CommandArgs

Each entry is the full path of a file to print, handled in order. With an empty list the event does nothing. If one file fails, the remaining files of that event are skipped.

## HandlerArgs

None.

## Example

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
