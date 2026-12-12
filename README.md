# Crestron DSP AES67 subscription driver
## What is it?
This is a Crestron driver to allow subscriptions to NVX AES67 audio streams to be managed on a [Crestron DSP 1283](https://www.crestron.com/Products/Catalog/Inactive/Discontinued/D/DSP-1283)
from inside SIMPL code.

It will probably work on the Crestron DSP-1281, and may work on other Dante devices that use the Brooklyn II card. 
You will need to up the MAX_CHANNEL constant on the SIMPL+ module if there are more than 32 channels.

Subscribing to an AES67 stream from another DSP-1283 device does work, but subscribing a DSP to it's own 
multicast stream does not work.

This is an initial release to get the code into a managed repo. Improved documentation and examples to follow if
there is interest.

## Why was it written
I wanted to be able to control AES67 subscriptions on the DSP as easily as I could with other NVX devices. This can
already be done by using Dante Domain Controller, but that seems a bit over the top to control a couple of DSP boxes
that will only ever talk AES67.  

## System requirements
This was developed on a CP4. Not tested on other series 4 or Virtual Control, but should work.

Before deploying this code you should check that AES67 subscriptions are already working in Dante Controller from NVX to 
DSP devices. The DSP may need the Brooklyn card updated to support AES67, see the resources tab on the product page linked above.

This is not expected to work on DSPs that have been enrolled in Dante Domain Manager, or are locked in Dante Controller.

## How to install
Add the .usp and .clz files into your project or library folder. Build the .usp in Simpl+ as usual.

## Using the driver
Add the DSP1283 AES67 Source Subscriber module to your project, it will appear under Receiver / Processor once correctly installed and built.

### Subscription
To subscribe a channel on the DSP, set subscribe_ip$ to the IP address of the stream, and the subscribe_channel# to the channel within the 
subscription to connect to. On NVX channel 1 is left, channel 2 right. Then pulse the subscribe signal for the channel.

### Unsubscribe
Pulse the unsubscribe signal for the channel. 

### Automatic subscribe / unsubscribe
If the auto_subscribe signal is high, writing a stream IP to subscribe_ip$ will cause an immediate subscribe to that IP without needing to pulse 
subscribe. Likewise writing an empty string to subscribe_ip$ will cause an immediate unsubscribe. This is the same behaviour as an NVX device.

## Example code
I've left the SIMPL project in the repo that I used during development to test routing salvos. It's used by manually toggling signals in the debugger, there's no control panel.  

## Limitations
This driver only handles AES67 subscriptions, it cannot subscribe to native Dante streams.

A Dante AES67 subscription should also include an SDP session id. This driver isn't using those, and depending on network architecture 
the process won't be receiving SDP announcements to obtain it. The result of not having them is that you don't get 
the green tick boxes appearing on the matrix crosspoints in the Dante Controller routing view. The subscriptions are visible from the controller device view though, and can be manually managed from there if needed.

The feedback only updates as a result of a successful action within the driver, it won't track other controllers changing the DSP 
subscriptions. Tracking external changes would require subscription to Dante multicast announcements, which also may not be visible to the 
controller if on a different VLAN, unless the switching fabric is configured to allow the subscription.

There's also not a huge amount of error checking, but the driver does wait for an OK acknowledgement before updating the feedback.

## Development
This was created by observing packet captures in Wireshark as I subscribed and unsubscribed to NVX streams on the DSP, then playing back those captures
changing values as required. Anything other than NVX AES67 streams may not work, especially if different resolution and sample rates. 
