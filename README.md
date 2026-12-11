# Email Share

A Windows app that shares what is on the screen, and the Microsoft Edge page address, by email. A large Share button stays in a corner. One click shows a confirmation. Send emails a screenshot and the page address through Gmail.

## Run

```powershell
dotnet run --project src/EmailShare
```

The first launch opens Settings. The Share button appears after those settings are saved.

## Gmail

The app sends with a Gmail app password. This is not the normal Gmail password. The sending account needs 2-Step Verification.

1. On the Gmail account that will send the mail, open Google Account, then Security.
2. Turn on 2-Step Verification if it is not already on.
3. Search for App passwords, and create one named Email Share.
4. Paste the 16-character password into Settings.

Use **Send test email** before leaving the computer with the person who will use the Share button. Later, leave the password box blank to keep the saved password.

Settings are stored in `%AppData%\EmailShare\settings.json`. Windows encrypts the app password for the current user.

Right-click the Share button to open Settings or to exit. Starting the app again while it is already open also opens Settings.

Start with Windows is on by default. Turn it off in Settings if the button should not come back at sign-in.

## Tests

```powershell
dotnet test
```
