# Curl Configuration

The Curl handler simulates command-line web traffic by running `curl` against URLs. Use `"HandlerType": "Curl"`. It works on any platform where `curl` is on the PATH (included in current Windows, macOS and most Linux distributions).

## Commands

The Command is not a keyword: it is run as a curl request too. Each event:

1. Waits `DelayBefore`.
2. Runs `curl <Command>`, then `curl <CommandArg>` for each non-empty CommandArg, in order.
3. Waits `DelayAfter`.

Each run is reported to the server with the full curl arguments and output. The reported output accumulates: each report also contains the output of every earlier request in that handler.

## CommandArgs

Each CommandArg (and the Command) is the argument string passed to `curl`: usually just a URL, but any curl options can be added, for example `"-s -L https://www.example.com/"`. No shell is involved, so pipes, redirection and shell variables do not work.

The client adds `-A "<user agent>"` unless the string already contains `--user-agent ` or `-A`. The user agent is picked at random from the files in the client's `config/user-agents/` folder when the handler starts, and is used for every request after that.

So make the Command a URL as well. A word such as `random` is treated by curl as a host name; that request fails, and the CommandArgs still run.

## HandlerArgs

| Key | Type | Default | Effect |
|---|---|---|---|
| `stickiness` | integer 0-100 | 0 | Percent chance, after each Command or CommandArg request, of following links from the returned page (see Stickiness). 0 never follows links. |
| `stickiness-depth-min` | integer | 1 | Fewest links followed in a row. |
| `stickiness-depth-max` | integer | 10 | Links followed in a row stay below this number: from `stickiness-depth-min` up to `stickiness-depth-max` - 1. When min is above max, no links are followed. |

### Stickiness

When the roll succeeds, the handler picks a number of links from `stickiness-depth-min` up to `stickiness-depth-max` - 1, then for each one: takes the `<a href>` links from the output (for the first link, the accumulated output described above), picks one at random (links on the same site first), requests it with curl (adding `-A` as above), reports it, and waits. The wait is the `DelayAfter` of the last event that finished with one above 0, or 500 ms before that. Relative links are resolved against the scheme, host and port of the request. It stops early when a page has no usable links.

Links are only followed after a request that is a bare URL, such as `https://www.example.com/`. A request with curl options (`-s -L https://...`) is still made but never followed. Link URLs are lower-cased. Links starting with `//` and links in the client's deny list are skipped. Followed links are requested as bare URLs; they do not trigger further stickiness of their own.

## Example

```json
{
  "TimeLineHandlers": [
    {
      "HandlerType": "Curl",
      "Initial": "",
      "UtcTimeOn": "00:00:00",
      "UtcTimeOff": "24:00:00",
      "Loop": true,
      "TimeLineEvents": [
        {
          "Command": "https://www.example.com/",
          "CommandArgs": [
            "-s -L https://intranet.example.org/news",
            "-s https://192.0.2.50/status"
          ],
          "DelayBefore": 3000,
          "DelayAfter": {"random": true, "min": 30000, "max": 90000}
        }
      ]
    }
  ]
}
```

## Notes

- `DelayBefore` and `DelayAfter` are milliseconds: a number, or `{"random": true, "min": ..., "max": ...}`. A string such as `"5000"` counts as 0. `delay-jitter` is not supported.
- Each request waits for curl to finish. Add `--max-time <seconds>` to a request that may hang.
- curl's standard output is captured and reported; its standard error (including `-v` output and errors) is not.
