namespace DSP1283_AES67;
        // class declarations
         class AES67DSP;
     class AES67DSP 
    {
        // class delegates
        delegate FUNCTION myDelegate ( SIMPLSHARPSTRING data );
        delegate FUNCTION myIndexedDelegate ( INTEGER index , SIMPLSHARPSTRING data );

        // class events

        // class functions
        FUNCTION init ( STRING controllerIP );
        FUNCTION subscribeRTP ( INTEGER rxChannel , STRING subscribeIp , INTEGER sourceMulticastChannel , INTEGER rtpPort );
        FUNCTION unSubscribeRTP ( INTEGER rxChannel );
        SIGNED_LONG_INTEGER_FUNCTION GetHashCode ();
        STRING_FUNCTION ToString ();

        // class variables
        INTEGER __class_id__;

        // class properties
        DelegateProperty myDelegate DSPStatus;
        DelegateProperty myIndexedDelegate subscribedIp;
    };

