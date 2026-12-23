# Crestron DSP AES67 subscription driver
## What is it?
This is a Crestron driver to allow subscriptions to NVX AES67 audio streams to be managed on a [Crestron DSP 1283](https://www.crestron.com/Products/Catalog/Inactive/Discontinued/D/DSP-1283) from inside SIMPL code.

It will probably work on the Crestron DSP-1281, and may work on other Dante devices that use the Brooklyn II card. You will need to up the MAX_CHANNEL constant on the SIMPL+ module if there are more than 32 channels.

This is an initial release to get the code into a managed repo. Improved documentation and examples to follow if there is interest.

## Why was it written
I wanted to be able to control AES67 subscriptions on the DSP as easily as I could with other NVX devices. This can already be done by using Dante Domain Manager and Audinate's Crestron Control Module for Dante, but having to host / support / licence DDM to control a handful of DSP channels seems excessive. Not only financially, but the ongoing tech debt in supporting the additional hardware / OS / software etc. for DDM on a Crestron installation that would normally not require any routine servicing.  

## System requirements
This was developed on a CP4. Not tested on other Series 4 or Virtual Control, but should work.

Before deploying this code you should check that AES67 subscriptions are already working in Dante Controller from NVX to DSP devices. The DSP may need the Brooklyn card updated to support AES67, see the resources tab on the product page linked above.

This is not expected to work on DSPs that have been enrolled in Dante Domain Manager, or are locked in Dante Controller.

## How to install
Add the .usp and .clz files into your project or library folder. Build the .usp in Simpl+ as usual.

The other files are not required to run the driver.

## Using the driver
Add the DSP1283 AES67 Source Subscriber module to your project, it will appear under Receiver / Processor once correctly installed and built. You should set the dsp_address$ field in the driver to the IP address (not hostname) of the DSP Dante interface. Multiple instances of the driver can be added to control multiple DSPs.  

### Subscription
To subscribe a single channel on the DSP, set subscribe_ip$ to the IP address of the stream, and the subscribe_channel# to the channel within the 
subscription to connect to. Then pulse the subscribe signal for the channel.

In case it's not clear - For a stereo NVX stream you need to make two subscriptions, one to subscribe_channel# 1 and a second to subscribe_channel# 2 using the same subscribe_ip$ but on a different DSP channel, to make the stereo source available on the DSP.

### Unsubscribe
Pulse the unsubscribe signal for the channel. 

### Automatic subscribe / unsubscribe
If the auto_subscribe signal is high, writing a stream IP to subscribe_ip$ will cause an immediate subscribe to that IP without needing to pulse 
subscribe. Likewise writing an empty string to subscribe_ip$ will cause an immediate unsubscribe. This is the same behaviour as an NVX device.

## Example code
I've left the SIMPL project in the repo that I used during development to test routing salvos. It's used by manually toggling signals in the debugger, there's no UI panels.  

## Limitations
This was written to support managing AES67 subscriptions on a DSP-1283 running firmware DSP-86x_128x 1.00.262.019 with DSP-128x_AES 1.0.7 on the Brooklyn card. It has not been tested against any other devices or firmware. Other Dante devices responding to this driver are a happy coincidence, not by design.

Subscribing to an AES67 stream from another DSP-1283 device does work, but subscribing a DSP to it's own multicast stream does not work.

This driver only handles AES67 subscriptions, it cannot subscribe to native Dante streams.

The processor running the driver needs to be able to write to UDP port 4440 at the IP address of the DSP Dante interface. If you are running fully segregated media and control networks, then additional firewall rules / routes may be required to allow this.

You don't get the green tick boxes appearing on the matrix crosspoints in the Dante Controller routing view for subscriptions this driver creates, this is because the subscriptions don't reference the SDP session ID of the source. The subscriptions are visible from the controller device view though, and can be manually managed from there if needed. I did consider if it were possible to listen for SDP announcements in the driver to include in the subscription, but they are only broadcast on the media network, so do not reach a processor on a segregated control network. 

The feedback only updates as a result of a successful action within the driver, it won't track other controllers changing the DSP subscriptions. Tracking external changes would require subscription to Dante multicast announcements, which also may not be visible to the controller on a segregated control network, so it's currently out of scope.

There's also not a huge amount of error checking, but the driver does wait for an OK acknowledgement before updating the feedback. Although an OK is returned if you subscribe to a non existent stream.

## Development
This was created by observing packet captures in Wireshark as I subscribed and unsubscribed to NVX streams on the DSP, then playing back those captures
changing values as required. Anything other than NVX AES67 streams may not work, especially if different resolution and sample rates. 

This was created in an afternoon, so is not an exhaustive implementation of the protocol, but it's enough to do what I need it to do. It does contain a couple of code snippets suggested by Google Gemini, but is otherwise my own work. 

The Visual Studio solution is included in the repo. 

## Licence
This is licensed under the MIT License, see LICENSE.txt

